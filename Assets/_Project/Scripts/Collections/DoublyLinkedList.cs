// DoublyLinkedList<T>: Çift yönlü bağlı liste. Her düğüm önündekini (Prev) ve arkasındakini (Next) bilir.
// Oyunda nerede? Vagon zinciri: baştaki düğüm lokomotif, ardından gelenler vagonlar.
// Neden dizi değil? Ortadan vagon çıkarınca dizide herkes kayar: O(n).
// Burada sadece iki komşunun bağlantısı değişir: O(1).

namespace Game.Collections
{
    // Zincirin tek bir halkası.
    public class DLNode<T>
    {
        public T Value;        // Halkanın taşıdığı veri (oyunda: vagonun Transform'u)
        public DLNode<T> Next; // Arkadaki halka
        public DLNode<T> Prev; // Öndeki halka

        public DLNode(T value)
        {
            Value = value;
        }
    }

    public sealed class DoublyLinkedList<T>
    {
        public DLNode<T> Head; // İlk halka (lokomotif)
        public DLNode<T> Tail; // Son halka (en arkadaki vagon)
        public int Count;

        // Zincirin sonuna ekler. Tail bilindiği için listeyi gezmeye gerek yok. Big-O: O(1)
        public DLNode<T> AddLast(T value)
        {
            DLNode<T> newNode = new DLNode<T>(value);
            if (Head == null)
            {
                // Liste boşsa yeni halka hem baş hem sondur.
                Head = newNode;
                Tail = newNode;
            }
            else
            {
                Tail.Next = newNode;
                newNode.Prev = Tail;
                Tail = newNode;
            }
            Count++;
            return newNode;
        }

        // Verilen halkayı zincirden söker, iki komşusunu birbirine bağlar. Big-O: O(1)
        public void Remove(DLNode<T> node)
        {
            if (node.Prev != null)
            {
                node.Prev.Next = node.Next;
            }
            else
            {
                Head = node.Next; // Baştaki söküldüyse yeni baş, arkasındakidir.
            }

            if (node.Next != null)
            {
                node.Next.Prev = node.Prev;
            }
            else
            {
                Tail = node.Prev; // Sondaki söküldüyse yeni son, önündekidir.
            }

            node.Next = null;
            node.Prev = null;
            Count--;
        }
    }
}
