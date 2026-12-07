using System;
using Faemiyah.Ui.Components;
using Microsoft.AspNetCore.Components;

namespace Faemiyah.BtDamageResolver.Client.Logic;

/// <summary>
/// A component which re-renders when the target number update of a single unit changes.
/// </summary>
public abstract class TargetNumberAwareComponent : BaseFaemiyahComponent, IDisposable
{
    /// <summary>
    /// The timestamp of the target number update this component last rendered for.
    /// </summary>
    protected DateTime TargetNumberTimeStamp { get; private set; }

    /// <summary>
    /// The ID of the unit whose target number updates trigger a re-render.
    /// </summary>
    protected abstract Guid TargetNumberUnitId { get; }

    [Inject]
    private UserStateController TargetNumberStateController { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the target number subscription.
    /// </summary>
    /// <param name="disposing">Whether managed resources should be released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            TargetNumberStateController.OnTargetNumbersUpdated -= CheckRefresh;
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        TargetNumberTimeStamp = GetTargetNumberTimeStamp();
        TargetNumberStateController.OnTargetNumbersUpdated += CheckRefresh;
    }

    // Only re-render when the target number update for THIS unit actually changed,
    // rather than on every global target number packet.
    private void CheckRefresh()
    {
        var timeStamp = GetTargetNumberTimeStamp();
        if (timeStamp != TargetNumberTimeStamp)
        {
            TargetNumberTimeStamp = timeStamp;
            InvokeStateChange();
        }
    }

    private DateTime GetTargetNumberTimeStamp()
    {
        return TargetNumberStateController.GetTargetNumberUpdate(TargetNumberUnitId)?.TimeStamp ?? DateTime.MinValue;
    }
}
