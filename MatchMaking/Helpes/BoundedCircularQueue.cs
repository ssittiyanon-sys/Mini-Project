namespace MatchmakingAPI.Helpers;

public class BoundedCircularQueue<T>
{
    private readonly T[] _items;
    private readonly int _capacity;
    private int _front = 0;
    private int _rear = 0;
    private int _count = 0;
    private readonly object _lock = new();

    public BoundedCircularQueue(int capacity = 10)
    {
        _capacity = capacity;
        _items = new T[capacity];
    }

    public int Count { get { lock (_lock) return _count; } }
    public int Capacity => _capacity;

    // เสียบหลัง (Enqueue)
    public bool TryEnqueue(T item)
    {
        lock (_lock)
        {
            if (_count == _capacity) return false; // เต็มแล้ว

            _items[_rear] = item;
            _rear = (_rear + 1) % _capacity; // ชนขอบแล้ววนกลับ 0
            _count++;
            return true;
        }
    }

    // ดึงหน้า (Dequeue) ทีละ 1 คน
    public bool TryDequeue(out T? item)
    {
        lock (_lock)
        {
            if (_count == 0)
            {
                item = default;
                return false;
            }

            item = _items[_front];
            _items[_front] = default!;
            _front = (_front + 1) % _capacity; // ชนขอบแล้ววนกลับ 0
            _count--;
            return true;
        }
    }

    // ดึงออกทีเดียวทั้งห้องเมื่อคนครบ (เช่น ครบ 10 คน)
    public bool TryDequeueMatch(int matchSize, out List<T> players)
    {
        lock (_lock)
        {
            players = new List<T>();
            if (_count < matchSize) return false; // คนยังไม่ครบห้อง

            for (int i = 0; i < matchSize; i++)
            {
                players.Add(_items[_front]);
                _items[_front] = default!;
                _front = (_front + 1) % _capacity;
                _count--;
            }
            return true;
        }
    }
}