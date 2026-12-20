using System.Runtime.InteropServices;

namespace BuddyAlgorithm;

static class Program
{
    static void Main(string[] args)
    {
        //Test2();
        Test3();
    }
    
    public static void Test1()
    {
        var buddy = new BuddySystem();
        Console.WriteLine("Изначальное состояние памяти");
        Console.WriteLine(buddy.GetMemorySnapshot());
        
        var index = buddy.AllocatePrint(1100);
        buddy.FreePrint(index);
        var index2 = buddy.AllocatePrint(1100);
        buddy.FreePrint(index2);
        var index3 = buddy.AllocatePrint(1100);
        buddy.FreePrint(index3);
    }

    public static void Test2()
    {
        var buddy = new BuddySystem();
        Console.WriteLine("Изначальное состояние памяти");
        Console.WriteLine(buddy.GetMemorySnapshot());
        var index = buddy.AllocatePrint(12600);
        var index2 = buddy.AllocatePrint(124);
        buddy.FreePrint(index2);
        buddy.FreePrint(index);
        var index3 = buddy.AllocatePrint(1100);
        var index4 = buddy.AllocatePrint(1110);
        var index6 = buddy.AllocateMemory(11000);
        buddy.FreePrint(index3);
        buddy.FreePrint(index4);
        buddy.FreePrint(index6);
    }
    
    public static void Test3()
    {
        var buddy = new BuddySystem();
        Console.WriteLine("Изначальное состояние памяти");
        Console.WriteLine(buddy.GetMemorySnapshot());
        var indexes = new ushort[10];
        var sizes = new ushort[10]{1100, 128, 300, 300, 1100, 42, 42, 4200, 127, 1};
        for(int i = 0; i < 10; ++i)
        {
            indexes[i] = buddy.AllocatePrint(sizes[i]);
        }
        for(int i = 0; i < 10; ++i)
        {
            buddy.FreePrint(indexes[i]);
        }
    }
    
    public static ushort AllocatePrint(this BuddySystem buddy, ushort size)
    {
        Console.WriteLine($"\nЗапрос выделения памяти на {size} байт");
        var index = buddy.AllocateMemory(size);
        Console.WriteLine(buddy.GetMemorySnapshot());
        return index;
    }
    
    public static void FreePrint(this BuddySystem buddy, ushort index)
    {
        Console.WriteLine($"\nЗапрос освобождения памяти по адресу {index}");
        buddy.FreeMemory(index);
        Console.WriteLine(buddy.GetMemorySnapshot());
    }
    
}