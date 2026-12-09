---
id: csharp.algorithms.trees
title: Деревья и обходы
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 7
requires: [csharp.algorithms.recursion]
quickCheck: [tree-depth, inorder-bst, bfs-queue, bst-search]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-org
type: choice
prompt: В компании у каждого сотрудника один начальник, а у директора начальника нет. Какой структурой удобно описать такую иерархию?
options:
  - "Деревом: директор — корень, у каждого узла один родитель и сколько угодно подчинённых"
  - "Массивом, отсортированным по фамилии"
  - "Очередью"
  - "Хеш-множеством"
answer: 0
explain: |
  Дерево — это иерархия: один корень, у каждого узла ровно один родитель. Так же устроены папки, DOM-дерево страницы, меню.
```

::::

::::part Деревья и двоичные деревья поиска

### Что такое дерево

**Дерево** — набор узлов, связанных отношением «родитель — потомок»:

- **корень** — единственный узел без родителя;
- у каждого другого узла ровно **один родитель**;
- **лист** — узел без потомков;
- **высота** (глубина) — число уровней от корня до самого дальнего листа.

На собеседованиях чаще всего встречается **двоичное (бинарное) дерево**: у каждого узла не больше двух потомков — левый и правый.

```csharp
public class Node
{
    public int Value;
    public Node? Left;  // null — потомка нет
    public Node? Right;

    public Node(int value, Node? left = null, Node? right = null)
    {
        Value = value;
        Left = left;
        Right = right;
    }
}
```

### Рекурсия — естественный язык деревьев

Дерево — это корень плюс два **поддерева**, каждое из которых тоже дерево. Поэтому почти любая задача решается по шаблону: «ответ для `null`» (базовый случай) + «ответ для узла через ответы левого и правого поддерева».

```csharp
static int Height(Node? node)
{
    if (node == null)
        return 0;  // пустое дерево
    return 1 + Math.Max(Height(node.Left), Height(node.Right));
}

static int Count(Node? node) =>
    node == null ? 0 : 1 + Count(node.Left) + Count(node.Right);
```

Каждый узел посещается один раз — O(n) по времени. Глубина рекурсии равна высоте дерева.

### Двоичное дерево поиска

**Двоичное дерево поиска** (binary search tree, BST) — двоичное дерево с правилом: для каждого узла все значения **слева меньше**, а **справа больше** его значения.

```
        8
      /   \
     3     10
    / \      \
   1   6      14
```

Поиск идёт как бинарный поиск: сравниваем с узлом и уходим влево или вправо, отбрасывая половину дерева.

```csharp
static bool Contains(Node? node, int x)
{
    while (node != null)
    {
        if (x == node.Value)
            return true;
        node = x < node.Value ? node.Left : node.Right;
    }
    return false;
}
```

### Сбалансированность

Поиск, вставка и удаление в BST стоят O(h), где h — высота. В **сбалансированном** дереве высота ≈ log n, и операции — O(log n). Но если вставлять уже отсортированные числа 1, 2, 3, 4…, каждый новый узел идёт вправо, и дерево вырождается в «палку» высотой n — O(n), как список.

Поэтому в библиотеках используют **самобалансирующиеся** деревья (красно-чёрные, AVL), которые перестраиваются при вставке. В .NET на красно-чёрном дереве построены `SortedSet<T>` и `SortedDictionary<TKey, TValue>` — отсюда их O(log n). Индексы в базах данных — тоже деревья (B-деревья), только с большим числом потомков у узла.

```quiz
id: tree-depth
type: output
prompt: Что выведет код?
code: |
  var root = new Node(1,
      new Node(2, new Node(4), null),
      new Node(3));
  Console.WriteLine($"{Height(root)} {Count(root)}");

  static int Height(Node? n) => n == null ? 0 : 1 + Math.Max(Height(n.Left), Height(n.Right));
  static int Count(Node? n) => n == null ? 0 : 1 + Count(n.Left) + Count(n.Right);

  public class Node(int value, Node? left = null, Node? right = null)
  {
      public int Value = value;
      public Node? Left = left;
      public Node? Right = right;
  }
answer: "3 4"
explain: |
  Самый длинный путь: 1 → 2 → 4 — три уровня. Узлов четыре: 1, 2, 3, 4.
variants:
  - code: |
      var root = new Node(5, null, new Node(6, null, new Node(7)));
      Console.WriteLine($"{Height(root)} {Count(root)}");

      static int Height(Node? n) => n == null ? 0 : 1 + Math.Max(Height(n.Left), Height(n.Right));
      static int Count(Node? n) => n == null ? 0 : 1 + Count(n.Left) + Count(n.Right);

      public class Node(int value, Node? left = null, Node? right = null)
      {
          public int Value = value;
          public Node? Left = left;
          public Node? Right = right;
      }
    answer: "3 3"
    explain: |
      Все узлы идут вправо — дерево выродилось в «палку»: высота равна числу узлов.
```

```quiz
id: bst-search
type: choice
prompt: "В двоичном дереве поиска с корнем 8, левым потомком 3 и правым 10 ищут число 6. Куда пойдёт поиск от корня?"
options:
  - "Влево, к 3: 6 меньше 8, а все меньшие значения лежат слева"
  - "Вправо, к 10"
  - "Сначала в оба поддерева"
  - "Поиск сразу закончится: 6 нет среди трёх узлов"
answer: 0
explain: |
  Правило BST: слева меньше, справа больше. Правое поддерево можно не смотреть совсем.
variants:
  - prompt: В двоичное дерево поиска по очереди вставили 1, 2, 3, 4, 5. Какая у него высота и сколько стоит поиск?
    options:
      - "Высота 5, поиск O(n): дерево выродилось в цепочку"
      - "Высота 3, поиск O(log n)"
      - "Высота 1, поиск O(1)"
      - "Высота 2, поиск O(log n)"
    answer: 0
    explain: |
      Каждый следующий элемент больше предыдущего и идёт вправо. Без балансировки отсортированный ввод даёт «палку».
```

```quiz
id: sorted-set-tree
type: choice
prompt: Почему поиск в SortedSet<T> работает за O(log n)?
options:
  - "SortedSet построен на самобалансирующемся красно-чёрном дереве, его высота ≈ log n"
  - "SortedSet хранит элементы в хеш-таблице"
  - "SortedSet перебирает элементы с конца"
  - "SortedSet хранит только log n элементов"
answer: 0
explain: |
  Балансировка не даёт дереву выродиться, поэтому путь от корня до любого узла короткий.
```

::::

::::part Обходы

### Обход в глубину

**Обход** — посетить все узлы по одному разу. Обход **в глубину** (depth-first search, DFS) уходит по ветке до листа и только потом возвращается. Для двоичного дерева есть три порядка — они различаются тем, **когда** обрабатывается сам узел:

- **прямой** (pre-order): узел → левое → правое;
- **симметричный** (in-order): левое → узел → правое;
- **обратный** (post-order): левое → правое → узел.

```csharp
static void InOrder(Node? node, List<int> result)
{
    if (node == null)
        return;
    InOrder(node.Left, result);   // сначала всё меньшее
    result.Add(node.Value);       // потом сам узел
    InOrder(node.Right, result);  // потом всё большее
}
```

Для дерева выше (8, 3, 10, 1, 6, 14):

- прямой: 8, 3, 1, 6, 10, 14;
- симметричный: 1, 3, 6, 8, 10, 14;
- обратный: 1, 6, 3, 14, 10, 8.

Главное свойство: **симметричный обход BST выдаёт значения по возрастанию**. Так проверяют, что дерево — правильное BST, и находят k-й наименьший элемент.

Где пригодятся остальные: прямой — скопировать дерево или вывести структуру папок (сначала папка, потом её содержимое); обратный — удалить дерево или посчитать размер папок (сначала размеры детей, потом сумма).

### Обход в ширину

Обход **в ширину** (breadth-first search, BFS) идёт **по уровням**: сначала корень, потом все узлы на глубине 1, потом на глубине 2 и т. д. Рекурсия здесь не помогает — нужна **очередь**:

```csharp
static List<int> LevelOrder(Node? root)
{
    var result = new List<int>();
    if (root == null)
        return result;
    var queue = new Queue<Node>();
    queue.Enqueue(root);
    while (queue.Count > 0)
    {
        var node = queue.Dequeue();  // первый в очереди
        result.Add(node.Value);
        if (node.Left != null) queue.Enqueue(node.Left);
        if (node.Right != null) queue.Enqueue(node.Right);
    }
    return result;
}
```

Очередь работает по принципу «первым пришёл — первым ушёл»: потомки добавляются в конец и ждут, пока обработается весь текущий уровень. Для нашего дерева: 8, 3, 10, 1, 6, 14.

Если в том же коде заменить `Queue` на `Stack`, получится обход в глубину без рекурсии.

### Когда что

- **BFS** — кратчайший путь в невзвешенном графе (минимальное число шагов), вывод по уровням, минимальная глубина дерева.
- **DFS** — проверить свойство всего дерева, найти путь, посчитать что-то по поддеревьям. Код короче благодаря рекурсии.

Оба обхода — O(n) по времени. Память: DFS — O(h) на стек, BFS — O(ширина уровня) на очередь.

### Графы — кратко

Граф — узлы и связи между ними без ограничения «один родитель»: дороги между городами, друзья в соцсети, зависимости пакетов. Дерево — частный случай графа без циклов. Обходы те же, но в графе могут быть циклы, поэтому нужно множество **посещённых** вершин (`HashSet`), иначе обход зациклится. Граф обычно хранят как **список смежности**: `Dictionary<int, List<int>>` — для каждой вершины список соседей.

```quiz
id: inorder-bst
type: output
prompt: Что выведет код?
code: |
  var root = new Node(5, new Node(2, null, new Node(4)), new Node(9));
  var r = new List<int>();
  In(root, r);
  Console.WriteLine(string.Join(",", r));

  static void In(Node? n, List<int> r)
  {
      if (n == null) return;
      In(n.Left, r);
      r.Add(n.Value);
      In(n.Right, r);
  }

  public class Node(int value, Node? left = null, Node? right = null)
  {
      public int Value = value;
      public Node? Left = left;
      public Node? Right = right;
  }
answer: "2,4,5,9"
explain: |
  Симметричный обход BST идёт слева направо по значениям: 2, затем её правый потомок 4, затем корень 5, затем 9.
variants:
  - code: |
      var root = new Node(5, new Node(2, null, new Node(4)), new Node(9));
      var r = new List<int>();
      Pre(root, r);
      Console.WriteLine(string.Join(",", r));

      static void Pre(Node? n, List<int> r)
      {
          if (n == null) return;
          r.Add(n.Value);
          Pre(n.Left, r);
          Pre(n.Right, r);
      }

      public class Node(int value, Node? left = null, Node? right = null)
      {
          public int Value = value;
          public Node? Left = left;
          public Node? Right = right;
      }
    answer: "5,2,4,9"
    explain: |
      Прямой обход: сначала узел, потом левое поддерево целиком, потом правое.
```

```quiz
id: bfs-queue
type: choice
prompt: Какая структура данных нужна для обхода дерева в ширину (по уровням)?
options:
  - "Queue<T>: потомки встают в конец и ждут, пока обработается текущий уровень"
  - "Stack<T>"
  - "HashSet<T>"
  - "SortedSet<T>"
answer: 0
explain: |
  Очередь выдаёт узлы в порядке добавления, то есть уровень за уровнем. Стек дал бы обход в глубину.
variants:
  - prompt: Что получится, если в обходе в ширину заменить Queue на Stack?
    options:
      - "Обход в глубину без рекурсии"
      - "Тот же обход в ширину"
      - "Бесконечный цикл"
      - "Ошибка компиляции"
    answer: 0
    explain: |
      Стек выдаёт последний добавленный узел, поэтому обход уходит вглубь ветки, прежде чем вернуться.
```

```quiz
id: graph-visited
type: choice
prompt: Почему при обходе графа, в отличие от дерева, нужно множество посещённых вершин?
options:
  - "В графе бывают циклы, и без отметок обход будет ходить по ним бесконечно"
  - "Чтобы обход шёл по возрастанию"
  - "Множество ускоряет очередь"
  - "В дереве оно тоже обязательно"
answer: 0
explain: |
  В дереве к узлу ведёт ровно один путь. В графе A → B → A — и без `visited` обход не закончится.
```

:::level middle

### Проверка BST

Частая ловушка: проверять только `left.Value < node.Value < right.Value`. Этого мало — правило касается **всех** узлов поддерева. Правильно передавать вниз допустимый диапазон `(min, max)`: в левое поддерево — `(min, node.Value)`, в правое — `(node.Value, max)`. Или сделать симметричный обход и проверить, что значения строго возрастают.

### Наименьший общий предок

Наименьший общий предок (LCA) двух узлов BST находится одним спуском от корня: если оба значения меньше узла — идём влево, оба больше — вправо, иначе текущий узел и есть ответ. O(h).

```quiz
id: validate-bst
type: choice
level: middle
prompt: "Дерево: корень 10, левый потомок 5, у пятёрки правый потомок 12. У каждого узла левый потомок меньше, а правый больше его. Это корректное BST?"
options:
  - "Нет: 12 лежит в левом поддереве корня 10, а там все значения должны быть меньше 10"
  - "Да: каждая пара родитель-потомок упорядочена правильно"
  - "Да, если высота меньше 3"
  - "Нет: у пятёрки нет левого потомка"
answer: 0
explain: |
  Правило BST касается всех узлов поддерева, а не только прямых потомков. Проверка передаёт вниз допустимый диапазон значений.
```

:::

::::

::::practice

```quiz
id: inorder-task
type: code
lang: csharp
prompt: |
  Допишите методы `Height` и `InOrder` для двоичного дерева. `Height` возвращает число уровней (у пустого дерева 0). `InOrder` возвращает значения в симметричном порядке: левое поддерево, узел, правое поддерево. Можно добавить свой вспомогательный метод.
starter: |
  public class Node
  {
      public int Value;
      public Node? Left;
      public Node? Right;

      public Node(int value, Node? left = null, Node? right = null)
      {
          Value = value;
          Left = left;
          Right = right;
      }
  }

  public static class Trees
  {
      public static int Height(Node? root)
      {
      }

      public static List<int> InOrder(Node? root)
      {
      }
  }
tests: |
  var root = new Node(8,
      new Node(3, new Node(1), new Node(6, new Node(4), new Node(7))),
      new Node(10, null, new Node(14)));
  Assert.Equal(4, Trees.Height(root));
  Assert.Equal(new List<int> { 1, 3, 4, 6, 7, 8, 10, 14 }, Trees.InOrder(root));
  Assert.Equal(0, Trees.Height(null));
  Assert.Equal(new List<int>(), Trees.InOrder(null));
  Assert.Equal(1, Trees.Height(new Node(5)));
solution: |
  public class Node
  {
      public int Value;
      public Node? Left;
      public Node? Right;

      public Node(int value, Node? left = null, Node? right = null)
      {
          Value = value;
          Left = left;
          Right = right;
      }
  }

  public static class Trees
  {
      public static int Height(Node? root)
      {
          if (root == null)
              return 0;
          return 1 + Math.Max(Height(root.Left), Height(root.Right));
      }

      public static List<int> InOrder(Node? root)
      {
          var result = new List<int>();
          Walk(root, result);
          return result;
      }

      private static void Walk(Node? node, List<int> result)
      {
          if (node == null)
              return;
          Walk(node.Left, result);
          result.Add(node.Value);
          Walk(node.Right, result);
      }
  }
explain: |
  Оба метода — шаблон «ответ для `null` + ответ через поддеревья». Один список передаётся во вспомогательный метод, чтобы не создавать и не склеивать списки на каждом уровне.
variants:
  - prompt: |
      Допишите методы `Insert` и `Contains` для двоичного дерева поиска. `Insert` вставляет значение и возвращает корень (для пустого дерева — новый узел); повторное значение не вставляется. `Contains` проверяет, есть ли значение, за O(h) — спуском от корня.
    starter: |
      public class Node
      {
          public int Value;
          public Node? Left;
          public Node? Right;

          public Node(int value)
          {
              Value = value;
          }
      }

      public static class Bst
      {
          public static Node Insert(Node? root, int value)
          {
          }

          public static bool Contains(Node? root, int value)
          {
          }
      }
    tests: |
      Node? root = null;
      foreach (var x in new[] { 8, 3, 10, 1, 6, 14, 6 })
          root = Bst.Insert(root, x);
      Assert.Equal(8, root!.Value);
      Assert.Equal(3, root.Left!.Value);
      Assert.Equal(6, root.Left.Right!.Value);
      Assert.Null(root.Left.Right.Left);
      Assert.True(Bst.Contains(root, 14));
      Assert.False(Bst.Contains(root, 7));
      Assert.False(Bst.Contains(null, 1));
    solution: |
      public class Node
      {
          public int Value;
          public Node? Left;
          public Node? Right;

          public Node(int value)
          {
              Value = value;
          }
      }

      public static class Bst
      {
          public static Node Insert(Node? root, int value)
          {
              if (root == null)
                  return new Node(value);
              if (value < root.Value)
                  root.Left = Insert(root.Left, value);
              else if (value > root.Value)
                  root.Right = Insert(root.Right, value);
              return root;
          }

          public static bool Contains(Node? root, int value)
          {
              var node = root;
              while (node != null)
              {
                  if (value == node.Value)
                      return true;
                  node = value < node.Value ? node.Left : node.Right;
              }
              return false;
          }
      }
    explain: |
      Вставка спускается по правилу BST до пустого места и подвешивает там новый узел. Равное значение не попадает ни в одну ветку, поэтому повтор игнорируется. Поиск — тот же спуск циклом.
```

```quiz
id: bfs-task
type: code
lang: csharp
prompt: |
  Допишите метод `Levels`: он возвращает значения дерева по уровням — список списков, где `i`-й список содержит узлы глубины `i` слева направо. Используйте обход в ширину с очередью. Подсказка: в начале каждого уровня запомните `queue.Count` — столько узлов в нём.
starter: |
  public class Node
  {
      public int Value;
      public Node? Left;
      public Node? Right;

      public Node(int value, Node? left = null, Node? right = null)
      {
          Value = value;
          Left = left;
          Right = right;
      }
  }

  public static class Trees
  {
      public static List<List<int>> Levels(Node? root)
      {
      }
  }
tests: |
  var root = new Node(3, new Node(9), new Node(20, new Node(15), new Node(7)));
  var levels = Trees.Levels(root);
  Assert.Equal(3, levels.Count);
  Assert.Equal(new List<int> { 3 }, levels[0]);
  Assert.Equal(new List<int> { 9, 20 }, levels[1]);
  Assert.Equal(new List<int> { 15, 7 }, levels[2]);
  Assert.Equal(0, Trees.Levels(null).Count);
solution: |
  public class Node
  {
      public int Value;
      public Node? Left;
      public Node? Right;

      public Node(int value, Node? left = null, Node? right = null)
      {
          Value = value;
          Left = left;
          Right = right;
      }
  }

  public static class Trees
  {
      public static List<List<int>> Levels(Node? root)
      {
          var result = new List<List<int>>();
          if (root == null)
              return result;
          var queue = new Queue<Node>();
          queue.Enqueue(root);
          while (queue.Count > 0)
          {
              int size = queue.Count;
              var level = new List<int>();
              for (int i = 0; i < size; i++)
              {
                  var node = queue.Dequeue();
                  level.Add(node.Value);
                  if (node.Left != null) queue.Enqueue(node.Left);
                  if (node.Right != null) queue.Enqueue(node.Right);
              }
              result.Add(level);
          }
          return result;
      }
  }
explain: |
  В момент начала уровня в очереди лежат ровно его узлы. Внутренний цикл забирает `size` узлов, а их потомки встают в очередь следом и образуют следующий уровень.
variants:
  - prompt: |
      Допишите метод `IsValidBst`: он проверяет, что дерево — корректное двоичное дерево поиска: для **каждого** узла все значения в левом поддереве строго меньше, а в правом строго больше. Сравнивать только с прямыми потомками недостаточно. Подсказка: передавайте вниз допустимый диапазон `(min, max)` типа `long`. Можно добавить свой вспомогательный метод.
    starter: |
      public class Node
      {
          public int Value;
          public Node? Left;
          public Node? Right;

          public Node(int value, Node? left = null, Node? right = null)
          {
              Value = value;
              Left = left;
              Right = right;
          }
      }

      public static class Trees
      {
          public static bool IsValidBst(Node? root)
          {
          }
      }
    tests: |
      Assert.True(Trees.IsValidBst(new Node(8, new Node(3, new Node(1), new Node(6)), new Node(10))));
      Assert.False(Trees.IsValidBst(new Node(10, new Node(5, null, new Node(12)), new Node(15))));
      Assert.False(Trees.IsValidBst(new Node(5, new Node(5))));
      Assert.True(Trees.IsValidBst(null));
      Assert.True(Trees.IsValidBst(new Node(int.MaxValue, new Node(int.MinValue))));
    solution: |
      public class Node
      {
          public int Value;
          public Node? Left;
          public Node? Right;

          public Node(int value, Node? left = null, Node? right = null)
          {
              Value = value;
              Left = left;
              Right = right;
          }
      }

      public static class Trees
      {
          public static bool IsValidBst(Node? root) => Check(root, long.MinValue, long.MaxValue);

          private static bool Check(Node? node, long min, long max)
          {
              if (node == null)
                  return true;
              if (node.Value <= min || node.Value >= max)
                  return false;
              return Check(node.Left, min, node.Value) && Check(node.Right, node.Value, max);
          }
      }
    explain: |
      Каждый узел должен лежать строго внутри диапазона, который задали его предки. Уходя влево, сужаем верхнюю границу, вправо — нижнюю. `long` позволяет взять границы шире любых `int`, включая `int.MinValue` и `int.MaxValue`.
```

::::

::::traps

- **Базовый случай — `null`**: пустое поддерево обрабатывается первым.
- **Сложность BST — O(h)**, а не O(log n): несбалансированное дерево вырождается в список.
- **Симметричный обход BST** даёт значения по возрастанию.
- **Обход в ширину — очередь**, в глубину — рекурсия или стек.
- **Уровни в BFS:** фиксируйте `queue.Count` в начале уровня.
- **В графе нужен `visited`**, иначе циклы зациклят обход.
- **Проверка BST** — диапазоном `(min, max)`, а не сравнением с прямыми потомками.
- **Глубина рекурсии = высота дерева**: для вырожденных деревьев — явный стек.

::::

::::summary

```quiz
id: trees-recall
type: recall
prompt: Что нужно знать о деревьях, двоичных деревьях поиска и обходах?
answer: |
  **Дерево:** корень, у каждого узла один родитель, листья, высота. Двоичное — не больше двух потомков. Решения рекурсивны: ответ для `null` + ответ через поддеревья (высота, количество) — O(n), глубина = высота.
  **BST:** слева меньше, справа больше (для всех узлов поддерева). Поиск и вставка спуском — O(h). Сбалансированное — O(log n), отсортированный ввод без балансировки — «палка», O(n). `SortedSet`/`SortedDictionary` — красно-чёрное дерево; индексы БД — B-деревья.
  **DFS:** прямой (узел, лево, право), симметричный (лево, узел, право — по возрастанию в BST), обратный (лево, право, узел). Рекурсия или `Stack`.
  **BFS:** очередь, по уровням; размер уровня — `queue.Count` в начале. Кратчайший путь в невзвешенном графе.
  **Графы:** список смежности `Dictionary<int, List<int>>`, обязательно `visited`.
  **Middle:** проверка BST диапазоном `(min, max)` или возрастанием симметричного обхода; LCA в BST — один спуск.
```

::::

::::test

```quiz
id: test-terms
type: multi
part: "Деревья и двоичные деревья поиска"
prompt: Какие утверждения о дереве верны?
options:
  - "У дерева ровно один корень — узел без родителя"
  - "У каждого узла, кроме корня, ровно один родитель"
  - "Лист — узел без потомков"
  - "У каждого узла ровно два потомка"
answer: [0, 1, 2]
explain: |
  Число потомков в общем дереве любое, а в двоичном — не больше двух.
```

```quiz
id: test-height
type: output
part: "Деревья и двоичные деревья поиска"
prompt: Что выведет код?
code: |
  var root = new Node(1, new Node(2, new Node(3, new Node(4))), new Node(5));
  Console.WriteLine(H(root));

  static int H(Node? n) => n == null ? 0 : 1 + Math.Max(H(n.Left), H(n.Right));

  public class Node(int value, Node? left = null, Node? right = null)
  {
      public int Value = value;
      public Node? Left = left;
      public Node? Right = right;
  }
answer: "4"
explain: |
  Самая длинная ветка: 1 → 2 → 3 → 4. Правая ветка с 5 короче.
```

```quiz
id: test-bst-rule
type: choice
part: "Деревья и двоичные деревья поиска"
prompt: Какое правило выполняется в двоичном дереве поиска?
options:
  - "Для каждого узла все значения левого поддерева меньше, а правого — больше его значения"
  - "Каждый узел больше обоих своих потомков"
  - "Все листья находятся на одном уровне"
  - "Значения идут по возрастанию сверху вниз"
answer: 0
explain: |
  Правило касается целых поддеревьев. «Узел больше потомков» — это другая структура, куча.
```

```quiz
id: test-bst-cost
type: choice
part: "Деревья и двоичные деревья поиска"
prompt: Какая сложность у поиска в несбалансированном двоичном дереве поиска в худшем случае?
options:
  - "O(n)"
  - "O(log n)"
  - "O(1)"
  - "O(n log n)"
answer: 0
explain: |
  Если дерево выродилось в цепочку, поиск проходит все узлы. O(log n) гарантирует только сбалансированное дерево.
```

```quiz
id: test-sorted-structures
type: choice
part: "Деревья и двоичные деревья поиска"
prompt: На какой структуре построен SortedDictionary<TKey, TValue> в .NET?
options:
  - "На красно-чёрном дереве — самобалансирующемся двоичном дереве поиска"
  - "На хеш-таблице"
  - "На отсортированном массиве"
  - "На связном списке"
answer: 0
explain: |
  Поэтому его операции — O(log n), а перебор идёт в порядке ключей.
```

```quiz
id: test-preorder
type: output
part: "Обходы"
prompt: Что выведет код?
code: |
  var root = new Node(1, new Node(2, new Node(4), new Node(5)), new Node(3));
  var r = new List<int>();
  Post(root, r);
  Console.WriteLine(string.Join(",", r));

  static void Post(Node? n, List<int> r)
  {
      if (n == null) return;
      Post(n.Left, r);
      Post(n.Right, r);
      r.Add(n.Value);
  }

  public class Node(int value, Node? left = null, Node? right = null)
  {
      public int Value = value;
      public Node? Left = left;
      public Node? Right = right;
  }
answer: "4,5,2,3,1"
explain: |
  Обратный обход: сначала оба поддерева, потом узел. Корень всегда последний.
variants:
  - code: |
      var root = new Node(1, new Node(2, new Node(4), new Node(5)), new Node(3));
      var r = new List<int>();
      Pre(root, r);
      Console.WriteLine(string.Join(",", r));

      static void Pre(Node? n, List<int> r)
      {
          if (n == null) return;
          r.Add(n.Value);
          Pre(n.Left, r);
          Pre(n.Right, r);
      }

      public class Node(int value, Node? left = null, Node? right = null)
      {
          public int Value = value;
          public Node? Left = left;
          public Node? Right = right;
      }
    answer: "1,2,4,5,3"
    explain: |
      Прямой обход: узел, потом левое поддерево целиком, потом правое. Корень всегда первый.
```

```quiz
id: test-inorder-sorted
type: choice
part: "Обходы"
prompt: Какой обход двоичного дерева поиска выдаёт значения по возрастанию?
options:
  - "Симметричный (in-order): левое, узел, правое"
  - "Прямой (pre-order)"
  - "Обратный (post-order)"
  - "В ширину"
answer: 0
explain: |
  Сначала все меньшие значения (левое поддерево), потом сам узел, потом все большие.
```

```quiz
id: test-bfs-order
type: output
part: "Обходы"
prompt: Что выведет код?
code: |
  var root = new Node(1, new Node(2, new Node(4)), new Node(3, null, new Node(5)));
  var q = new Queue<Node>();
  q.Enqueue(root);
  var r = new List<int>();
  while (q.Count > 0)
  {
      var n = q.Dequeue();
      r.Add(n.Value);
      if (n.Left != null) q.Enqueue(n.Left);
      if (n.Right != null) q.Enqueue(n.Right);
  }
  Console.WriteLine(string.Join(",", r));

  public class Node(int value, Node? left = null, Node? right = null)
  {
      public int Value = value;
      public Node? Left = left;
      public Node? Right = right;
  }
answer: "1,2,3,4,5"
explain: |
  Обход в ширину идёт по уровням: 1, затем 2 и 3, затем 4 и 5.
```

```quiz
id: test-bfs-use
type: choice
part: "Обходы"
prompt: Каким обходом искать минимальное число шагов между двумя вершинами невзвешенного графа?
options:
  - "В ширину: вершины посещаются в порядке удалённости от начала"
  - "В глубину"
  - "Симметричным"
  - "Любым, результат одинаковый"
answer: 0
explain: |
  BFS сначала обходит все вершины на расстоянии 1, потом 2 и т. д. Первое попадание в цель — кратчайший путь. DFS может уйти по длинной ветке.
```

```quiz
id: test-graph-visited
type: find-bug
part: "Обходы"
prompt: Обход графа зависает, если в графе есть цикл. В какой строке нужно исправление?
code: |
  static List<int> Bfs(Dictionary<int, List<int>> graph, int start)
  {
      var order = new List<int>();
      var queue = new Queue<int>();
      queue.Enqueue(start);
      while (queue.Count > 0)
      {
          int v = queue.Dequeue();
          order.Add(v);
          foreach (var next in graph[v])
              queue.Enqueue(next);
      }
      return order;
  }
answer: [4, 11]
explain: |
  Нет множества посещённых вершин: рядом с очередью (строка 4) нужен `var visited = new HashSet<int> { start };`, а в строке 11 добавлять в очередь только вершины, для которых `visited.Add(next)` вернул `true`.
```

```quiz
id: test-validate
type: choice
part: "Обходы"
level: middle
prompt: Почему для проверки BST недостаточно сравнивать каждый узел только с его прямыми потомками?
options:
  - "Правило касается всех узлов поддерева: внук может нарушить порядок относительно деда"
  - "Прямых потомков может не быть"
  - "Сравнение с потомками занимает O(n²)"
  - "Достаточно, это полная проверка"
answer: 0
explain: |
  Например, 12 в левом поддереве корня 10 больше своего родителя 5, но нарушает правило относительно корня. Правильная проверка передаёт вниз диапазон `(min, max)`.
```

```quiz
id: test-lca
type: choice
part: "Обходы"
level: middle
prompt: Как найти наименьшего общего предка двух значений в BST?
options:
  - "Спускаться от корня: оба меньше узла — влево, оба больше — вправо, иначе текущий узел и есть ответ"
  - "Обойти всё дерево в ширину и сравнить уровни"
  - "Взять корень: он общий предок всех узлов"
  - "Отсортировать значения и взять среднее"
answer: 0
explain: |
  Узел, где значения «расходятся» по разные стороны (или совпадает с одним из них), — самый глубокий общий предок. O(h).
```

::::
