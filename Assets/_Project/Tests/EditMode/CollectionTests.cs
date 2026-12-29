// Koleksiyonların birim testleri. Unity'de: Window > General > Test Runner > EditMode > Run All
// Amaç oyunu değil, hataların saklandığı uç durumları denemek: boş, dolu, başa sarma, büyüme.

using System.Collections.Generic;
using NUnit.Framework;
using Game.Collections;

namespace Game.Tests
{
    public class ArrayStackTests
    {
        [Test]
        public void Pop_ReturnsLastPushedFirst()
        {
            var stack = new ArrayStack<int>(4);
            stack.Push(1);
            stack.Push(2);

            Assert.IsTrue(stack.TryPop(out int first));
            Assert.AreEqual(2, first); // Son giren ilk çıkmalı (LIFO)
            Assert.IsTrue(stack.TryPop(out int second));
            Assert.AreEqual(1, second);
        }

        [Test]
        public void Pop_WhenEmpty_ReturnsFalse()
        {
            var stack = new ArrayStack<int>(4);
            Assert.IsFalse(stack.TryPop(out _));
        }

        [Test]
        public void Push_BeyondCapacity_KeepsEveryItem()
        {
            // Geri sarmayı bozan eski hatanın testi: 64'ten sonrası kaybolmamalı.
            var stack = new ArrayStack<int>(64);
            for (int i = 0; i < 200; i++) stack.Push(i);

            Assert.AreEqual(200, stack.Count);
            for (int i = 199; i >= 0; i--)
            {
                Assert.IsTrue(stack.TryPop(out int value));
                Assert.AreEqual(i, value);
            }
        }

        [Test]
        public void Peek_ReadsDepthWithoutRemoving()
        {
            var stack = new ArrayStack<int>(4);
            stack.Push(10);
            stack.Push(20);

            Assert.IsTrue(stack.TryPeek(0, out int top));
            Assert.AreEqual(20, top);
            Assert.IsTrue(stack.TryPeek(1, out int below));
            Assert.AreEqual(10, below);
            Assert.IsFalse(stack.TryPeek(2, out _));
            Assert.AreEqual(2, stack.Count);
        }

        [Test]
        public void Clear_EmptiesStack()
        {
            var stack = new ArrayStack<string>(2);
            stack.Push("a");
            stack.Clear();
            Assert.AreEqual(0, stack.Count);
            Assert.IsFalse(stack.TryPop(out _));
        }
    }

    public class RingQueueTests
    {
        // Kuyruğu sonuna kadar boşaltıp çıkış sırasını listeye yazar.
        private static List<int> Drain(RingQueue<int> queue)
        {
            var result = new List<int>();
            while (queue.Count > 0) result.Add(queue.Dequeue());
            return result;
        }

        [Test]
        public void Enqueue_AfterWrap_GrowKeepsOrder()
        {
            var queue = new RingQueue<int>(4);
            queue.Enqueue(1); queue.Enqueue(2); queue.Enqueue(3);
            queue.Dequeue(); queue.Dequeue();              // Baş ilerledi
            for (int i = 4; i <= 7; i++) queue.Enqueue(i); // Başa sarma + büyüme

            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 7 }, Drain(queue));
        }

        [Test]
        public void Dequeue_WhenEmpty_ReturnsDefault()
        {
            var queue = new RingQueue<int>(2);
            Assert.AreEqual(0, queue.Dequeue());
            Assert.AreEqual(0, queue.Count);
        }

        [Test]
        public void Indexer_AfterWrap_ReadsAndWritesCorrectItem()
        {
            var queue = new RingQueue<int>(3);
            queue.Enqueue(1); queue.Enqueue(2); queue.Enqueue(3);
            queue.Dequeue();
            queue.Enqueue(4); // Dizinin başına sardı

            Assert.AreEqual(2, queue[0]);
            Assert.AreEqual(4, queue[2]);
            queue[2] = 99;
            CollectionAssert.AreEqual(new[] { 2, 3, 99 }, Drain(queue));
        }

        [Test]
        public void ZeroCapacity_StillWorks()
        {
            var queue = new RingQueue<int>(0);
            queue.Enqueue(5);
            queue.Enqueue(6);
            CollectionAssert.AreEqual(new[] { 5, 6 }, Drain(queue));
        }
    }

    public class DoublyLinkedListTests
    {
        [Test]
        public void Remove_Middle_LinksNeighbours()
        {
            var list = new DoublyLinkedList<int>();
            var first = list.AddLast(1);
            var middle = list.AddLast(2);
            var last = list.AddLast(3);

            list.Remove(middle);

            Assert.AreEqual(2, list.Count);
            Assert.AreSame(last, first.Next);
            Assert.AreSame(first, last.Prev);
        }

        [Test]
        public void Remove_HeadThenTail_LeavesEmptyList()
        {
            var list = new DoublyLinkedList<int>();
            var first = list.AddLast(1);
            var last = list.AddLast(2);

            list.Remove(first);
            Assert.AreSame(last, list.Head);
            list.Remove(last);

            Assert.IsNull(list.Head);
            Assert.IsNull(list.Tail);
            Assert.AreEqual(0, list.Count);
        }
    }

    public class GraphTests
    {
        [Test]
        public void UndirectedEdge_ConnectsBothWays()
        {
            var graph = new Graph<string>();
            graph.AddEdge("A", "B");
            CollectionAssert.AreEqual(new[] { "B" }, graph.GetNeighbors("A"));
            CollectionAssert.AreEqual(new[] { "A" }, graph.GetNeighbors("B"));
        }

        [Test]
        public void DirectedEdge_ConnectsOneWay()
        {
            var graph = new Graph<string>();
            graph.AddEdge("A", "B", isDirected: true);
            Assert.AreEqual(0, graph.GetNeighbors("B").Count);
        }

        [Test]
        public void UnknownNode_ReturnsEmptyList()
        {
            var graph = new Graph<string>();
            Assert.AreEqual(0, graph.GetNeighbors("Yok").Count);
        }
    }

    public class MinHeapTests
    {
        [Test]
        public void Pop_ReturnsMostUrgentFirst()
        {
            var heap = new MinHeap<string>(2); // Küçük başlat ki büyüme de denensin
            heap.Push("normal", 2);
            heap.Push("vip", 1);
            heap.Push("acil", 0);

            heap.TryPop(out string first);
            heap.TryPop(out string second);
            heap.TryPop(out string third);
            CollectionAssert.AreEqual(new[] { "acil", "vip", "normal" }, new[] { first, second, third });
        }

        [Test]
        public void Pop_SamePriority_KeepsArrivalOrder()
        {
            var heap = new MinHeap<int>(4);
            for (int i = 0; i < 20; i++) heap.Push(i, 1);
            for (int i = 0; i < 20; i++)
            {
                Assert.IsTrue(heap.TryPop(out int value));
                Assert.AreEqual(i, value);
            }
        }

        [Test]
        public void Pop_WhenEmpty_ReturnsFalse()
        {
            var heap = new MinHeap<int>(4);
            Assert.IsFalse(heap.TryPop(out _));
        }

        [Test]
        public void Pop_ManyItems_ComesOutInOrder()
        {
            var heap = new MinHeap<int>(4);
            for (int i = 0; i < 100; i++) heap.Push(i * 37 % 100, i * 37 % 100); // Karışık sırayla ekle
            for (int i = 0; i < 100; i++)
            {
                heap.TryPop(out int value);
                Assert.AreEqual(i, value);
            }
            Assert.AreEqual(0, heap.Count);
        }
    }

    public class InsertionSortTests
    {
        [Test]
        public void SortDescending_BiggestFirst()
        {
            var names = new[] { "Kızıl", "Mavi", "Sarı" };
            var points = new[] { 4, 12, 9 };
            InsertionSort.SortDescending(names, points);
            CollectionAssert.AreEqual(new[] { "Mavi", "Sarı", "Kızıl" }, names);
            CollectionAssert.AreEqual(new[] { 12, 9, 4 }, points);
        }

        [Test]
        public void SortDescending_EqualPoints_KeepOrder()
        {
            var names = new[] { "A", "B", "C" };
            InsertionSort.SortDescending(names, new[] { 5, 7, 5 });
            CollectionAssert.AreEqual(new[] { "B", "A", "C" }, names);
        }

        [Test]
        public void SortDescending_EmptyList_DoesNothing()
        {
            InsertionSort.SortDescending(new string[0], new int[0]);
        }
    }

    public class ShortestPathTests
    {
        // A-B kısa ama C'den dolaşmak daha kısa: A-B 10, A-C 3, C-B 4
        private static ShortestPath<string> CreateFinder(out Graph<string> graph)
        {
            graph = new Graph<string>();
            graph.AddEdge("A", "B");
            graph.AddEdge("A", "C");
            graph.AddEdge("C", "B");
            return new ShortestPath<string>(graph, GetLength);
        }

        private static float GetLength(string a, string b)
        {
            string edge = a + b;
            if (edge == "AB" || edge == "BA") return 10f;
            if (edge == "AC" || edge == "CA") return 3f;
            return 4f;
        }

        [Test]
        public void TryFind_ChoosesShortestTotal()
        {
            var path = new List<string>();
            Assert.IsTrue(CreateFinder(out _).TryFind("A", "B", null, path));
            CollectionAssert.AreEqual(new[] { "A", "C", "B" }, path); // 3 + 4 = 7, 10'dan kısa
        }

        [Test]
        public void TryFind_BlockedFirstStep_TakesOtherWay()
        {
            var path = new List<string>();
            Assert.IsTrue(CreateFinder(out _).TryFind("A", "B", "C", path));
            CollectionAssert.AreEqual(new[] { "A", "B" }, path);
        }

        [Test]
        public void TryFind_NoRoad_ReturnsFalse()
        {
            var finder = CreateFinder(out Graph<string> graph);
            graph.AddNode("Ada");
            var path = new List<string>();
            Assert.IsFalse(finder.TryFind("A", "Ada", null, path));
            Assert.AreEqual(0, path.Count);
        }
    }
}
