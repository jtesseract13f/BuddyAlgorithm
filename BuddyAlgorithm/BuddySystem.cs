using System.Text;

namespace BuddyAlgorithm;

public class BuddySystem
{
    public BuddySystem()
    {
        Memory = new byte[(uint)Math.Pow(2, MaxPower)];
        WriteBlockHeader(new BlockInfo(true, MaxPower, 0, 0, 0));
    }
    private int MaxPower { get; } = 16;
    private int MinSizePower { get; set; } = 3;
    // по 2 байта на адреса и 1 байт под тэг+степень. В занятом блоке нет полей с адресами, поэтому заголовок занимает всего 1 байт
    private int BlockHeaderSize { get; set; } = 1;
    private byte[] Memory { get; }
    public ushort AllocateMemory(ushort size)
    {
        var head = FindFirstAvailBlock(0);
        var freeBlock = FindSuitableBlock(head, size);
        var block = BreakBlock(freeBlock, size);
        TakeBlock(block);
        return block.Index;
    }

    public void FreeMemory(ushort index)
    {
        FreeBlock(index);
        MergeBlocks(index);
    }

    private void FreeBlock(ushort index)
    {
        var block = ParseBlockHeader(index);
        var nextBlock = FindFirstAvailBlock(index);
        var pastBlockIndex = nextBlock.PastFreeBlockIndex!.Value;
        nextBlock.PastFreeBlockIndex = block.Index;
        WriteBlockHeader(nextBlock);
        var prevBlock = ParseBlockHeader(pastBlockIndex);
        prevBlock.NextFreeBlockIndex = block.Index;
        WriteBlockHeader(prevBlock);
        block.NextFreeBlockIndex = nextBlock.Index;
        block.PastFreeBlockIndex = prevBlock.Index;
        block.IsFree = true;
        WriteBlockHeader(block);
    }

    private void MergeBlocks(ushort index)
    {
        var block = ParseBlockHeader(index);
        while (true)
        {
            ushort buddyIndex;
            if (block.Index % (int)(Math.Pow(2, block.PowerSize + 1)) == 0)
            {
                buddyIndex = (ushort)(block.Index + Math.Pow(2, block.PowerSize));
                var buddy = ParseBlockHeader(buddyIndex);
                if (!buddy.IsFree || buddy.PowerSize != block.PowerSize || buddy.PowerSize == MaxPower) return;
                var nextBlock = ParseBlockHeader(buddy.NextFreeBlockIndex!.Value);
                nextBlock.PastFreeBlockIndex = block.Index;
                WriteBlockHeader(nextBlock);
                block = ParseBlockHeader(block.Index);
                ++block.PowerSize;
                block.NextFreeBlockIndex = buddy.NextFreeBlockIndex;
                WriteBlockHeader(block);
            }
            else
            {
                buddyIndex = (ushort)(block.Index - Math.Pow(2, block.PowerSize));
                var buddy = ParseBlockHeader(buddyIndex);
                if (!buddy.IsFree || buddy.PowerSize != block.PowerSize || buddy.PowerSize == MaxPower) return;
                var nextBlock = ParseBlockHeader(block.NextFreeBlockIndex!.Value);
                nextBlock.PastFreeBlockIndex = buddy.Index;
                WriteBlockHeader(nextBlock);
                buddy = ParseBlockHeader(buddy.Index);
                buddy.NextFreeBlockIndex = block.NextFreeBlockIndex;
                ++buddy.PowerSize;
                WriteBlockHeader(buddy);
                block = buddy;
            }
            Console.WriteLine(GetMemorySnapshot());
        }
    }

    private void TakeBlock(BlockInfo block)
    {
        var nextBlock = ParseBlockHeader(block.NextFreeBlockIndex!.Value);
        nextBlock.PastFreeBlockIndex = block.PastFreeBlockIndex;
        WriteBlockHeader(nextBlock);
        var prevBlock = ParseBlockHeader(block.PastFreeBlockIndex!.Value);
        prevBlock.NextFreeBlockIndex = block.NextFreeBlockIndex;
        WriteBlockHeader(prevBlock);
        block.IsFree = false;
        WriteBlockHeader(block);
    }

    private BlockInfo BreakBlock(BlockInfo block, ushort size)
    {
        while (Math.Pow(2, block.PowerSize-1)-BlockHeaderSize >= size
               && block.PowerSize > MinSizePower)
        {
            --block.PowerSize;
            var rightBlockIndex = (ushort)(block.Index + Math.Pow(2, block.PowerSize));
            var rightBlock = new BlockInfo(true, block.PowerSize, 
                block.NextFreeBlockIndex, 
                block.Index,
                rightBlockIndex);
            var nextBlockIndex = block.NextFreeBlockIndex!.Value;
            block.NextFreeBlockIndex = rightBlock.Index;
            WriteBlockHeader(block);
            WriteBlockHeader(rightBlock);
            var nextBlock = ParseBlockHeader(nextBlockIndex);
            nextBlock.PastFreeBlockIndex = rightBlock.Index;
            WriteBlockHeader(nextBlock);
            block = ParseBlockHeader(block.Index);
        }
        return block;
    }
    
    public BlockInfo FindSuitableBlock(BlockInfo block, int size)
    {
        var startIndex = block.Index;
        while (Math.Pow(2, block.PowerSize) - BlockHeaderSize < size)
        {
            block = ParseBlockHeader(block.NextFreeBlockIndex!.Value);
            if (block.Index == startIndex) throw new OutOfMemoryException($"Cannot find suitable block, start index: {startIndex}; size: {size}");
        }
        return block;
    }

    private BlockInfo FindFirstAvailBlock(ushort index)
    {
        var header = ParseBlockHeader(index);
        var currentIndex = index;
        while (!header.IsFree)
        {
            currentIndex += (ushort)Math.Pow(2, header.PowerSize);
            if (currentIndex == index) throw new FreeBlockNotFoundException($"Free block not found; Start index: {index}");
            header = ParseBlockHeader(currentIndex);
        }
        return header;
    }

    private BlockInfo ParseBlockHeader(ushort blockStartIndex)
    {
        var firstByte = Memory[blockStartIndex];
        var isFree = firstByte % 2 == 1;
        var powerSize = firstByte >> 1;
        if (powerSize == 0) throw new NotAHeaderException($"There are no header at index {blockStartIndex}");
        if (isFree)
            return new BlockInfo(isFree,
                powerSize,
                GetUshortFromMemory(blockStartIndex + 1),
                GetUshortFromMemory(blockStartIndex + 1 + 2),
                blockStartIndex);
        return new BlockInfo(isFree,
            powerSize, null, null,
            blockStartIndex);
    }

    private void WriteBlockHeader(BlockInfo blockInfo)
    {
        var firstByte = blockInfo.PowerSize << 1;
        if (blockInfo.IsFree)
        {
            firstByte += 1;
            WriteUshortToMemory(blockInfo.Index + 1, blockInfo.NextFreeBlockIndex!.Value);
            WriteUshortToMemory(blockInfo.Index + 1 + 2, blockInfo.PastFreeBlockIndex!.Value);
        }

        Memory[blockInfo.Index] = (byte)firstByte;
    }

    private ushort GetUshortFromMemory(int index)
    {
        ushort number = Memory[index];
        number <<= 8;
        number += Memory[index + 1];
        return number;
    }

    private void WriteUshortToMemory(int index, ushort number)
    {
        Memory[index] = (byte)(number >> 8);
        Memory[index + 1] = (byte)number;
    }

    public string GetMemorySnapshot()
    {
        var snapshot = new StringBuilder();
        ushort blockIndex = 0;

        while (blockIndex < Math.Pow(2, MaxPower))
        {
            var blockHeader = ParseBlockHeader(blockIndex);
            //snapshot.Append($"{blockHeader.Index}\t");

            var chunkSize = (ushort)Math.Pow(2, blockHeader.PowerSize);
            blockIndex += chunkSize;
            if (blockIndex == 0) break;
        }

        //snapshot.Append('\n');
        blockIndex = 0;

        while (blockIndex < Math.Pow(2, MaxPower))
        {
            var blockHeader = ParseBlockHeader(blockIndex);
            if (blockHeader.IsFree)
                snapshot.Append($"|-{Math.Pow(2, blockHeader.PowerSize)}-| ");
            else
                snapshot.Append($"|#{Math.Pow(2, blockHeader.PowerSize)}#| ");

            var chunkSize = (ushort)Math.Pow(2, blockHeader.PowerSize);
            blockIndex += chunkSize;
            if (blockIndex == 0) break;
        }

        return snapshot.ToString();
    }
}

public class BlockInfo(
    bool isFree,
    int powerSize,
    ushort? nextFreeBlockIndex,
    ushort? pastFreeBlockIndex,
    ushort index)
{
    public readonly ushort Index = index; //это поле не пишется в реальный заголовок
    public bool IsFree = isFree;
    public ushort? NextFreeBlockIndex = nextFreeBlockIndex;
    public ushort? PastFreeBlockIndex = pastFreeBlockIndex;
    public int PowerSize = powerSize;

    public override string ToString()
    {
        return $"Address: {Index}\n" +
               $"Is free: {IsFree}\n" +
               $"Size: {Math.Pow(2, PowerSize)}\n" +
               $"Next block: {NextFreeBlockIndex}\n" +
               $"Prev block: {PastFreeBlockIndex}\n";
    }
}