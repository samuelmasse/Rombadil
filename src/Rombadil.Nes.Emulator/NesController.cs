namespace Rombadil;

public class NesController
{
    private NesButtons currentState;
    private NesButtons latchedState;
    private int bitIndex;
    private bool strobe;

    public void SetButtons(NesButtons state) => currentState = state;

    public void Write(byte value)
    {
        bool newStrobe = (value & 1) != 0;
        if (strobe && !newStrobe)
        {
            latchedState = currentState;
            bitIndex = 0;
        }
        strobe = newStrobe;
    }

    public byte Read()
    {
        if (strobe)
        {
            latchedState = currentState;
            bitIndex = 0;
        }

        byte result = (byte)((((byte)latchedState >> bitIndex) & 1) | 0x40);
        if (bitIndex < 8)
            bitIndex++;

        return result;
    }

    public byte Peek()
    {
        var s = latchedState;
        var b = bitIndex;

        if (strobe)
        {
            s = currentState;
            b = 0;
        }

        byte result = (byte)((((byte)s >> b) & 1) | 0x40);

        return result;
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write((byte)currentState);
        writer.Write((byte)latchedState);
        writer.Write(bitIndex);
        writer.Write(strobe);
    }

    public void LoadState(BinaryReader reader)
    {
        currentState = (NesButtons)reader.ReadByte();
        latchedState = (NesButtons)reader.ReadByte();
        bitIndex = reader.ReadInt32();
        strobe = reader.ReadBoolean();
    }
}
