using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Events;
using Faemiyah.BtDamageResolver.Api.Constants;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Faemiyah.BtDamageResolver.Api.ClientInterface.Communicators;

/// <summary>
/// Base Redis implementation of a communicator.
/// </summary>
public abstract class RedisCommunicator : IDisposable
{
    /// <summary>
    /// The common client stream address.
    /// </summary>
    protected const string ClientStreamAddress = "general";

    /// <summary>
    /// The server stream address.
    /// </summary>
    protected const string ServerStreamAddress = "server";

    /// <summary>
    /// The prefix of player stream addresses.
    /// </summary>
    /// <remarks>
    /// Player names are user input, so the prefix keeps them from colliding with the fixed stream addresses.
    /// </remarks>
    private const string PlayerStreamAddressPrefix = "player_";

    /// <summary>
    /// The logging interface.
    /// </summary>
    protected readonly ILogger Logger;

    /// <summary>
    /// The JSON serializer options.
    /// </summary>
    protected readonly JsonSerializerOptions JsonSerializerOptions;

    /// <summary>
    /// The data helper.
    /// </summary>
    protected readonly DataHelper DataHelper;

    /// <summary>
    /// The Redis subscriber.
    /// </summary>
    protected ISubscriber RedisSubscriber;

    private readonly string _connectionString;
    private readonly RedisChannel _listenTarget;
    private ChannelMessageQueue _listenedMessageQueue;
    private ConnectionMultiplexer _redisConnectionMultiplexer;

    /// <summary>
    /// Initializes a new instance of the <see cref="RedisCommunicator"/> class.
    /// </summary>
    /// <param name="logger">The logging interface.</param>
    /// <param name="jsonSerializerOptions">JSON serializer options.</param>
    /// <param name="connectionString">The server connection string.</param>
    /// <param name="dataHelper">The data compression helper.</param>
    /// <param name="listenTarget">The target channel to listen to.</param>
    protected RedisCommunicator(ILogger logger, IOptions<JsonSerializerOptions> jsonSerializerOptions, string connectionString, DataHelper dataHelper, string listenTarget)
    {
        Logger = logger;
        JsonSerializerOptions = jsonSerializerOptions.Value;
        _connectionString = connectionString;
        DataHelper = dataHelper;
        _listenTarget = new RedisChannel(listenTarget, RedisChannel.PatternMode.Literal);

        Start();
    }

    /// <summary>
    /// Initialize.
    /// </summary>
    public void Start()
    {
        _redisConnectionMultiplexer = ConnectionMultiplexer.Connect(_connectionString);
        Subscribe();
    }

    /// <summary>
    /// Uninitialize.
    /// </summary>
    public void Stop()
    {
        Unsubscribe();
        _redisConnectionMultiplexer.CloseAsync();
    }

    /// <summary>
    /// The processor method to run on the listened queue.
    /// </summary>
    /// <param name="envelope">The envelope to process.</param>
    /// <returns>
    /// A task which completes when the listening queue finishes processing.
    /// </returns>
    protected abstract Task RunProcessorMethod(Envelope envelope);

    /// <summary>
    /// Additional subscriptions.
    /// </summary>
    protected virtual void SubscribeAdditional()
    {
    }

    /// <summary>
    /// Sends data to the selected communication endpoint.
    /// </summary>
    /// <param name="target">The target where to send data.</param>
    /// <param name="data">The data to send.</param>
    /// <remarks>
    /// Messages are published with <see cref="CommandFlags.FireAndForget"/>, so the publish does not
    /// wait for, and cannot report, the number of subscribers that received it.
    /// </remarks>
    protected void SendEnvelope(string target, Envelope data)
    {
        PublishToChannel(target, JsonSerializer.Serialize(data, JsonSerializerOptions));
    }

    /// <summary>
    /// Sends the same envelope to many communication endpoints, serializing it only once.
    /// </summary>
    /// <param name="targets">The targets where to send data.</param>
    /// <param name="data">The data to send.</param>
    /// <remarks>
    /// The envelope is identical for every recipient, so it is serialized a single time and the resulting
    /// payload (which base64-encodes the already-compressed data) is reused for each channel, rather than
    /// re-serializing it once per target.
    /// </remarks>
    protected void SendEnvelopeToMany(IEnumerable<string> targets, Envelope data)
    {
        var serializedEnvelope = JsonSerializer.Serialize(data, JsonSerializerOptions);
        foreach (var target in targets)
        {
            PublishToChannel(target, serializedEnvelope);
        }
    }

    private void PublishToChannel(string target, string serializedEnvelope)
    {
        var channel = new RedisChannel(target, RedisChannel.PatternMode.Literal);
        RedisSubscriber.Publish(channel, serializedEnvelope, CommandFlags.FireAndForget);
    }

    /// <summary>
    /// Gets the stream address of a player.
    /// </summary>
    /// <param name="playerId">The player ID.</param>
    /// <returns>The stream address of the player.</returns>
    protected static string GetPlayerStreamAddress(string playerId) => PlayerStreamAddressPrefix + playerId;

    /// <summary>
    /// Sends an error message to the specified player.
    /// </summary>
    /// <param name="playerId">The player to send the error message to.</param>
    /// <param name="errorMessage">The error message.</param>
    protected void SendErrorMessage(string playerId, string errorMessage)
    {
        SendSingle(GetPlayerStreamAddress(playerId), new Envelope(EventNames.ErrorMessage, DataHelper.Pack(new ClientErrorEvent(errorMessage))));
    }

    /// <summary>
    /// Send a message to a single client.
    /// </summary>
    /// <param name="clientName">The target where to send data.</param>
    /// <param name="envelope">The data to send.</param>
    protected void SendSingle(string clientName, Envelope envelope)
    {
        SendEnvelope(clientName, envelope);
    }

    /// <summary>
    /// Subscribe to the necessary communication endpoints.
    /// </summary>
    /// <remarks>
    /// The connection multiplexer reconnects and resubscribes automatically after a connection failure, so subscriptions must not be retried manually.
    /// Retrying would register the handlers again and deliver each message twice.
    /// </remarks>
    private void Subscribe()
    {
        RedisSubscriber = _redisConnectionMultiplexer.GetSubscriber();
        _listenedMessageQueue = RedisSubscriber.Subscribe(_listenTarget);
        _listenedMessageQueue.OnMessage(ProcessChannelMessage);
        SubscribeAdditional();
    }

    /// <summary>
    /// Deserializes and processes a single channel message, logging any unhandled exception.
    /// </summary>
    /// <param name="channelMessage">The raw channel message.</param>
    /// <returns>A task which completes when the message has been processed.</returns>
    /// <remarks>
    /// <see cref="ChannelMessageQueue.OnMessage(Func{ChannelMessage, Task})"/> observes the returned task only to
    /// serialize processing; it does not surface faults. Without this guard any exception thrown while handling a
    /// message would be silently swallowed (effectively <c>async void</c>), so we catch and log here.
    /// </remarks>
    protected async Task ProcessChannelMessage(ChannelMessage channelMessage)
    {
        try
        {
            var envelope = JsonSerializer.Deserialize<Envelope>(channelMessage.Message.ToString(), JsonSerializerOptions);
            await RunProcessorMethod(envelope).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Unhandled exception while processing a message on channel {Channel}.", channelMessage.Channel.ToString());
        }
    }

    /// <summary>
    /// Unsubscribe from the necessary communication endpoints.
    /// </summary>
    private void Unsubscribe()
    {
        RedisSubscriber.UnsubscribeAll();
        _listenedMessageQueue.Unsubscribe();
        _listenedMessageQueue = null;
        RedisSubscriber = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the Redis resources held by this communicator.
    /// </summary>
    /// <param name="disposing"><c>true</c> when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _listenedMessageQueue?.Unsubscribe();
        _listenedMessageQueue = null;
        RedisSubscriber?.UnsubscribeAll();
        RedisSubscriber = null;
        _redisConnectionMultiplexer?.Dispose();
        _redisConnectionMultiplexer = null;
    }
}