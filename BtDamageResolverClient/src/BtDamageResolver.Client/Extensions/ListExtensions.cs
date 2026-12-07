using System.Collections.Generic;

namespace Faemiyah.BtDamageResolver.Client.Extensions;

/// <summary>
/// Extensions for common list operations, mainly for moving specific items in an unit/weapon list.
/// </summary>
public static class ListExtensions
{
    /// <summary>
    /// Move an item up one step in the list.
    /// </summary>
    /// <remarks>If the item is not found or is already the first element, the list is not modified.</remarks>
    /// <typeparam name="T">The type of elements in the list.</typeparam>
    /// <param name="list">The list containing the item.</param>
    /// <param name="item">The item to move up.</param>
    /// <returns>True if the item was moved up; otherwise, false.</returns>
    public static bool MoveUp<T>(this IList<T> list, T item)
    {
        var index = list.IndexOf(item);
        
        if (index <= 0)
        {
            return false;
        }

        (list[index - 1], list[index]) = (list[index], list[index - 1]);
        
        return true;
    }

    /// <summary>
    /// Move an item down one step in the list.
    /// </summary>
    /// <remarks>If the item is not found or is already the last element, the list is not modified.</remarks>
    /// <typeparam name="T">The type of elements in the list.</typeparam>
    /// <param name="list">The list containing the item.</param>
    /// <param name="item">The item to move down.</param>
    /// <returns>True if the item was moved down; otherwise, false.</returns>
    public static bool MoveDown<T>(this IList<T> list, T item)
    {
        var index = list.IndexOf(item);

        if (index < 0 || index >= list.Count - 1)
        {
            return false;
        }

        (list[index], list[index + 1]) = (list[index + 1], list[index]);

        return true;
    }
}
