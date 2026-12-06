using JetBrains.Annotations;
using SR2MP.Shared.Utils;

namespace SR2MP.Packets.Utils;

/// <summary>
/// Base class for the view over a Lattice packet buffer.
/// </summary>
/// <remarks>Lattice owns the bytes; this adds the game's types on top, and keeps the API mods were built against.</remarks>
[PublicApi]
public abstract class PacketBuffer : IRecyclable
{
    private protected PacketBuffer() { }

    private protected abstract Lattice.Packets.PacketBuffer Inner { get; }

    /// <summary>
    /// Gets the current cursor position within the buffer.
    /// </summary>
    public int Position => Inner.Position;

    /// <inheritdoc cref="IRecyclable.IsRecycled"/>
    public bool IsRecycled { get; set; }

    /// <summary>
    /// Gets the total size of the readable/writable data represented by this buffer.
    /// </summary>
    public int DataSize => Inner.DataSize;

    /// <summary>
    /// Gets the byte at the specified index.
    /// </summary>
    /// <param name="index">The zero-based index of the byte to retrieve.</param>
    /// <returns>The byte value at <paramref name="index"/>.</returns>
    public byte this[int index] => Inner[index];

    /// <summary>
    /// Called when the buffer is recycled.
    /// </summary>
    protected virtual void OnRecycle() { }

    /// <summary>
    /// Moves the cursor forward by the specified number of bytes.
    /// </summary>
    /// <param name="count">The number of bytes to move forward.</param>
    public void MoveForward(int count) => Inner.MoveForward(count);

    /// <summary>
    /// Moves the cursor backward by the specified number of bytes.
    /// </summary>
    /// <param name="count">The number of bytes to move backward.</param>
    public void MoveBack(int count) => Inner.MoveBack(count);

    /// <summary>
    /// Finalizes any pending packed boolean state and aligns the buffer for subsequent operations.
    /// </summary>
    public void EndPackingBools() => Inner.EndPackingBools();

    /// <inheritdoc cref="IRecyclable.Recycle"/>
    public void Recycle() => OnRecycle();

    /// <inheritdoc/>
    public abstract void Dispose();

    /// <summary>
    /// Resets the cursor and the bit packing state.
    /// </summary>
    public void Clear() => Inner.Clear();

    /// <summary>
    /// Moves the cursor to an absolute position.
    /// </summary>
    /// <param name="pos">The position to move to.</param>
    public void SetCursor(int pos) => Inner.SetCursor(pos);

    /// <summary>
    /// Moves the cursor relative to an origin.
    /// </summary>
    /// <param name="offset">The offset from the origin.</param>
    /// <param name="origin">Where the offset is measured from.</param>
    public void Seek(int offset, SeekOrigin origin) => Inner.Seek(offset, origin);
}