---
id: csharp.collections.other
title: HashSet, Queue, Stack и другие коллекции
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 5
requires: [csharp.collections.dictionary]
quickCheck: [hashset-add, queue-order, stack-order, choose-collection]
testMinutes: 6
---

::::warmup

```quiz
id: hashset-add
type: output
prompt: Что выведет код?
code: |
  var tags = new HashSet<string>();
  bool a = tags.Add("cs");
  bool b = tags.Add("sql");
  bool c = tags.Add("cs");
  Console.WriteLine($"{a} {b} {c} {tags.Count}");
answer: "True True False 2"
explain: |
  `HashSet` хранит только уникальные элементы. Повторное добавление не бросает исключение, а возвращает `false`.
variants:
  - code: |
      var numbers = new HashSet<int> { 3, 1, 3, 2, 1 };
      Console.WriteLine(numbers.Count);
    answer: "3"
    explain: |
      Повторы при добавлении отбрасываются: остаются 1, 2 и 3.
```

::::

::::part HashSet: множество

**`HashSet<T>`** — множество: хранит **уникальные** элементы и быстро отвечает, есть ли элемент. Устроено как словарь без значений: та же хеш-таблица, поэтому `Add`, `Remove` и `Contains` — O(1) в среднем.

```csharp
var visited = new HashSet<string>();
visited.Add("/home");
visited.Add("/about");
visited.Add("/home");  // уже есть — вернёт false

Console.WriteLine(visited.Count);               // 2
Console.WriteLine(visited.Contains("/about"));  // True, за O(1)
```

Главное применение — **проверка наличия и удаление повторов**. `list.Contains(x)` в цикле даёт O(n²), а то же через `HashSet` — O(n).

Множество умеет операции из математики. Методы **меняют** множество, у которого вызваны:

```csharp
var backend = new HashSet<string> { "C#", "SQL", "Docker" };
var frontend = new HashSet<string> { "TypeScript", "Docker" };

var all = new HashSet<string>(backend);
all.UnionWith(frontend);  // объединение: C#, SQL, Docker, TypeScript

var common = new HashSet<string>(backend);
common.IntersectWith(frontend);  // пересечение: Docker

var onlyBack = new HashSet<string>(backend);
onlyBack.ExceptWith(frontend);  // разность: C#, SQL

bool same = backend.SetEquals(frontend);  // False: одинаковы ли наборы
bool any = backend.Overlaps(frontend);    // True: есть ли общие элементы
```

Порядок элементов в `HashSet` **не гарантирован**, обращения по индексу нет. Требования к элементам те же, что к ключам словаря: правильные `Equals` и `GetHashCode`, неизменяемые поля в хеше. Элементы по порядку хранит `SortedSet<T>`.

```quiz
id: hashset-intersect
type: output
prompt: Что выведет код? `Console.Write` печатает без перевода строки.
code: |
  var a = new HashSet<int> { 1, 2, 3, 4 };
  var b = new HashSet<int> { 3, 4, 5 };
  a.IntersectWith(b);
  Console.Write(a.Count);
  Console.Write(" ");
  Console.Write(b.Count);
answer: "2 3"
explain: |
  `IntersectWith` оставляет в `a` только общие элементы — 3 и 4. Множество `b` не меняется.
variants:
  - code: |
      var a = new HashSet<int> { 1, 2, 3, 4 };
      var b = new HashSet<int> { 3, 4, 5 };
      a.UnionWith(b);
      Console.Write(a.Count);
      Console.Write(" ");
      Console.Write(b.Count);
    answer: "5 3"
    explain: |
      `UnionWith` добавляет в `a` все элементы `b`, повторы отбрасываются: 1, 2, 3, 4, 5. `b` не меняется.
  - code: |
      var a = new HashSet<int> { 1, 2, 3, 4 };
      var b = new HashSet<int> { 3, 4, 5 };
      a.ExceptWith(b);
      Console.Write(a.Count);
      Console.Write(" ");
      Console.Write(b.Count);
    answer: "2 3"
    explain: |
      `ExceptWith` удаляет из `a` элементы, которые есть в `b`: остаются 1 и 2.
```

::::

::::part Queue и Stack

**`Queue<T>`** — очередь, **FIFO** (first in, first out): первым пришёл — первым ушёл, как очередь в магазине.

```csharp
var queue = new Queue<string>();
queue.Enqueue("первый");             // в конец
queue.Enqueue("второй");
Console.WriteLine(queue.Peek());     // первый: посмотреть, не забирая
Console.WriteLine(queue.Dequeue());  // первый: забрать из начала
Console.WriteLine(queue.Count);      // 1
```

**`Stack<T>`** — стек, **LIFO** (last in, first out): последним положили — первым взяли, как стопка тарелок.

```csharp
var stack = new Stack<string>();
stack.Push("первый");             // наверх
stack.Push("второй");
Console.WriteLine(stack.Peek());  // второй: верхний, не забирая
Console.WriteLine(stack.Pop());   // второй: забрать верхний
Console.WriteLine(stack.Pop());   // первый
```

![Очередь и стек](queue-stack.svg "Очередь отдаёт самый ранний элемент, стек — самый поздний")

`Dequeue`, `Pop` и `Peek` на **пустой** коллекции бросают `InvalidOperationException`. Безопасные версии — `TryDequeue`, `TryPop`, `TryPeek` с `out`-параметром. Все эти операции — O(1).

Где применяются:

- **очередь** — задачи на обработку по порядку поступления, обход дерева или графа «в ширину», буфер сообщений;
- **стек** — отмена действий (Undo), проверка парности скобок, разбор выражений, обход «в глубину». Стек вызовов методов в программе — тоже стек.

Для очереди с приоритетом есть **`PriorityQueue<TElement, TPriority>`**: `Dequeue` возвращает элемент с наименьшим приоритетом, а не самый ранний.

```quiz
id: queue-order
type: output
prompt: Что выведет код?
code: |
  var q = new Queue<int>();
  q.Enqueue(1);
  q.Enqueue(2);
  q.Enqueue(3);
  q.Dequeue();
  q.Enqueue(4);
  Console.WriteLine(string.Join(",", q));
answer: "2,3,4"
explain: |
  Очередь забирает из начала, а добавляет в конец. `Dequeue` убрал 1, `Enqueue(4)` поставил 4 в конец. Перебор идёт от начала очереди.
variants:
  - code: |
      var q = new Queue<string>();
      q.Enqueue("a");
      q.Enqueue("b");
      Console.WriteLine(q.Peek() + q.Dequeue() + q.Dequeue());
    answer: "aab"
    explain: |
      `Peek` смотрит первый элемент, не забирая его, поэтому первый `Dequeue` возвращает тот же `a`, а второй — `b`.
```

```quiz
id: stack-order
type: output
prompt: Что выведет код?
code: |
  var s = new Stack<int>();
  s.Push(1);
  s.Push(2);
  s.Push(3);
  s.Pop();
  s.Push(4);
  Console.WriteLine(string.Join(",", s));
answer: "4,2,1"
explain: |
  `Pop` убрал верхний элемент 3, `Push(4)` положил 4 наверх. Перебор стека идёт сверху вниз.
variants:
  - code: |
      var s = new Stack<char>();
      foreach (char c in "кот")
          s.Push(c);
      Console.WriteLine(string.Join("", s));
    answer: "ток"
    explain: |
      Последний положенный символ оказывается сверху, а перебор идёт сверху вниз — получается строка задом наперёд.
```

::::

::::part LinkedList и сортированные коллекции

**`LinkedList<T>`** — двусвязный список: каждый элемент — отдельный узел со ссылками на предыдущий и следующий.

- вставка и удаление **рядом с известным узлом** — O(1): поменять пару ссылок, ничего не сдвигая;
- доступа по индексу **нет**: чтобы найти пятый элемент, нужно пройти четыре узла — O(n);
- каждый узел — отдельный объект в куче, поэтому памяти больше, а перебор медленнее, чем у массива, из-за разбросанности по памяти.

На практике `LinkedList` нужен редко — например, для кэша, где элемент постоянно переносят в начало. В большинстве случаев `List<T>` быстрее даже со вставками.

**Сортированные коллекции** хранят элементы упорядоченными по ключу:

| Коллекция | Устройство | Операции | Когда |
|---|---|---|---|
| `SortedDictionary<TKey, TValue>` | дерево (красно-чёрное) | O(log n) | нужен словарь с перебором по порядку ключей |
| `SortedList<TKey, TValue>` | два отсортированных массива | поиск O(log n), вставка O(n) | данных мало или они редко меняются, важна память |
| `SortedSet<T>` | дерево | O(log n) | уникальные элементы по порядку, диапазоны `GetViewBetween` |

**O(log n)** — время растёт очень медленно: для миллиона элементов это около 20 шагов. Медленнее O(1) у `Dictionary`, но с порядком.

```quiz
id: sorted-dictionary-order
type: output
prompt: Что выведет код?
code: |
  var scores = new SortedDictionary<string, int>
  {
      ["Вера"] = 7,
      ["Анна"] = 9,
      ["Борис"] = 5
  };
  Console.WriteLine(string.Join(" ", scores.Keys));
answer: "Анна Борис Вера"
explain: |
  `SortedDictionary` хранит ключи упорядоченными, и перебор идёт по возрастанию ключей, а не в порядке добавления.
```

::::

::::part Как выбрать коллекцию

| Задача | Коллекция |
|---|---|
| Упорядоченный набор, доступ по индексу, добавление в конец | `List<T>` |
| Фиксированный размер, максимум скорости | массив `T[]` |
| Значение по ключу | `Dictionary<TKey, TValue>` |
| Уникальные элементы, проверка «есть ли» | `HashSet<T>` |
| Обработка по порядку поступления | `Queue<T>` |
| Последний пришёл — первый ушёл | `Stack<T>` |
| По приоритету | `PriorityQueue<TElement, TPriority>` |
| Словарь или множество с порядком по ключу | `SortedDictionary`, `SortedSet` |

**Интерфейсы коллекций.** В параметрах и свойствах обычно указывают не конкретный класс, а интерфейс с минимумом нужных возможностей:

| Интерфейс | Что умеет | Кто реализует |
|---|---|---|
| `IEnumerable<T>` | только перебор `foreach` | все коллекции |
| `IReadOnlyCollection<T>` | перебор и `Count` | все коллекции |
| `IReadOnlyList<T>` | плюс чтение по индексу | `List<T>`, массивы |
| `ICollection<T>` | плюс `Add`, `Remove`, `Contains`, `Clear` | `List<T>`, `HashSet<T>`… |
| `IList<T>` | плюс индексатор на запись, `Insert`, `RemoveAt` | `List<T>`, массивы |
| `IReadOnlyDictionary<TKey, TValue>` | чтение по ключу | `Dictionary` |

Метод, которому нужно только перебрать элементы, принимает `IEnumerable<T>` — тогда в него можно передать и массив, и список, и множество. А свойство, которое отдаёт внутренний список наружу, объявляют как `IReadOnlyList<T>`, чтобы снаружи его не изменили.

```quiz
id: choose-collection
type: choice
prompt: |
  Сервис получает поток заказов и должен обрабатывать их строго в порядке поступления. Какая коллекция подходит?
options:
  - "Queue<T>"
  - "Stack<T>"
  - "HashSet<T>"
  - "SortedSet<T>"
answer: 0
explain: |
  Очередь работает по принципу «первым пришёл — первым обработан».
variants:
  - prompt: |
      Редактор хранит действия пользователя, чтобы кнопка «Отменить» откатывала последнее из них. Какая коллекция подходит?
    options:
      - "Stack<T>"
      - "Queue<T>"
      - "HashSet<T>"
      - "SortedSet<T>"
    explain: |
      Отменяется последнее сделанное действие — это стек.
  - prompt: |
      Нужно быстро проверять, встречался ли уже IP-адрес среди обработанных запросов. Какая коллекция подходит?
    options:
      - "HashSet<T>"
      - "Queue<T>"
      - "Stack<T>"
      - "LinkedList<T>"
    explain: |
      Множество хранит уникальные элементы и отвечает на «есть ли» за O(1).
```

:::level middle

**Как устроены `Queue<T>` и `Stack<T>`.** Оба на массиве. Стек просто растёт с конца. Очередь — **кольцевой буфер**: индексы начала и конца ходят по кругу, поэтому `Dequeue` не сдвигает элементы. При заполнении массив, как у `List`, удваивается.

**`PriorityQueue`** устроена как **куча** в массиве — дерево, где каждый узел не больше своих потомков. Поэтому элемент с минимальным приоритетом всегда в корне, а `Enqueue` и `Dequeue` — O(log n): после изменения элемент «всплывает» или «тонет» по высоте дерева. В .NET куча четверичная (у узла до четырёх потомков): дерево ниже, чем у классической двоичной кучи. Перебор `PriorityQueue` идёт не по приоритету.

**Неизменяемые коллекции.** `ImmutableList<T>`, `ImmutableDictionary<TKey, TValue>` из `System.Collections.Immutable`: любое изменение возвращает новую коллекцию, переиспользуя большую часть старой. Удобны для общих данных между потоками. Есть и `FrozenDictionary` / `FrozenSet` (.NET 8): создаются один раз дольше, зато чтение из них быстрее обычного словаря — для справочников, которые не меняются.

```quiz
id: queue-ring-buffer
type: choice
level: middle
prompt: Почему Dequeue у Queue<T> работает за O(1), хотя очередь хранит элементы в массиве?
options:
  - "Очередь — кольцевой буфер: сдвигается индекс начала, а элементы остаются на местах"
  - "Dequeue сдвигает элементы, но параллельно"
  - "Очередь на самом деле устроена как связный список"
  - "Dequeue работает за O(n)"
answer: 0
explain: |
  Индексы начала и конца движутся по кругу. Когда конец доходит до границы массива, он продолжается с нулевой ячейки.
```

:::

::::

::::practice

```quiz
id: brackets-task
type: code
lang: csharp
prompt: |
  Допишите метод `IsBalanced`: он проверяет, что скобки `()`, `[]` и `{}` в строке расставлены парно и правильно вложены. Остальные символы игнорируются. Используйте `Stack<char>`.
starter: |
  public static class Brackets
  {
      public static bool IsBalanced(string text)
      {
      }
  }
tests: |
  Assert.True(Brackets.IsBalanced("(a[b]{c})"));
  Assert.True(Brackets.IsBalanced(""));
  Assert.False(Brackets.IsBalanced("(]"));
  Assert.False(Brackets.IsBalanced("(()"));
  Assert.False(Brackets.IsBalanced("())"));
  Assert.False(Brackets.IsBalanced("([)]"));
solution: |
  public static class Brackets
  {
      public static bool IsBalanced(string text)
      {
          var open = new Stack<char>();
          foreach (char c in text)
          {
              if (c == '(' || c == '[' || c == '{')
              {
                  open.Push(c);
              }
              else if (c == ')' || c == ']' || c == '}')
              {
                  if (open.Count == 0)
                      return false;
                  char last = open.Pop();
                  if ((c == ')' && last != '(') || (c == ']' && last != '[') || (c == '}' && last != '{'))
                      return false;
              }
          }
          return open.Count == 0;
      }
  }
explain: |
  Открывающая скобка кладётся в стек. Закрывающая должна совпасть с последней открытой — верхней в стеке. В конце стек должен опустеть: иначе остались незакрытые скобки.
variants:
  - prompt: |
      Допишите метод `LastN`: он возвращает последние `n` элементов последовательности в исходном порядке (или все, если их меньше `n`). Пройдите по элементам один раз и храните не больше `n` из них в `Queue<int>`.
    starter: |
      public static class Window
      {
          public static int[] LastN(IEnumerable<int> items, int n)
          {
          }
      }
    tests: |
      Assert.Equal(new[] { 3, 4, 5 }, Window.LastN(new[] { 1, 2, 3, 4, 5 }, 3));
      Assert.Equal(new[] { 1, 2 }, Window.LastN(new List<int> { 1, 2 }, 5));
      Assert.Equal(new int[0], Window.LastN(new[] { 1, 2 }, 0));
    solution: |
      public static class Window
      {
          public static int[] LastN(IEnumerable<int> items, int n)
          {
              var window = new Queue<int>();
              if (n <= 0)
                  return window.ToArray();
              foreach (int item in items)
              {
                  window.Enqueue(item);
                  if (window.Count > n)
                      window.Dequeue();
              }
              return window.ToArray();
          }
      }
    explain: |
      Очередь — скользящее окно: новый элемент встаёт в конец, а самый старый уходит из начала, когда элементов больше `n`. `ToArray` отдаёт их от начала очереди, то есть в исходном порядке.
```

```quiz
id: common-task
type: code
lang: csharp
prompt: |
  Допишите метод `Common`: он возвращает множество значений, которые есть в обоих массивах. Используйте `HashSet<int>`.
starter: |
  public static class Sets
  {
      public static HashSet<int> Common(int[] a, int[] b)
      {
      }
  }
tests: |
  Assert.True(Sets.Common(new[] { 1, 2, 3, 2 }, new[] { 2, 3, 4 }).SetEquals(new[] { 2, 3 }));
  Assert.Equal(0, Sets.Common(new[] { 1 }, new[] { 2 }).Count);
  Assert.Equal(0, Sets.Common(new int[0], new[] { 1 }).Count);
solution: |
  public static class Sets
  {
      public static HashSet<int> Common(int[] a, int[] b)
      {
          var result = new HashSet<int>(a);
          result.IntersectWith(b);
          return result;
      }
  }
explain: |
  Конструктор `HashSet` из массива сразу убирает повторы, а `IntersectWith` оставляет только общие элементы. Всё вместе — O(n + m) вместо двойного цикла.
```

::::

::::traps

- **`HashSet.Add` для существующего элемента возвращает `false`**, а не бросает исключение.
- **`UnionWith`, `IntersectWith`, `ExceptWith` меняют само множество**, а не возвращают новое.
- **`Dequeue`, `Pop`, `Peek` на пустой коллекции бросают `InvalidOperationException`.** Есть `TryDequeue`, `TryPop`.
- **Перебор `Stack` идёт сверху вниз**, `Queue` — от начала к концу.
- **У `LinkedList` нет доступа по индексу**, и он редко быстрее `List`.
- **Параметр, который только перебирают, — `IEnumerable<T>`**, а не `List<T>`.

::::

::::summary

```quiz
id: other-collections-recall
type: recall
prompt: Расскажите о HashSet, Queue, Stack, LinkedList и сортированных коллекциях и о том, как выбрать коллекцию и интерфейс для параметра.
answer: |
  **`HashSet<T>`** — уникальные элементы на хеш-таблице: `Add` (вернёт `false` для повтора), `Contains`, `Remove` — O(1). Операции множеств `UnionWith`, `IntersectWith`, `ExceptWith` меняют само множество. Порядок не гарантирован.
  **`Queue<T>`** — FIFO: `Enqueue`, `Dequeue`, `Peek`. **`Stack<T>`** — LIFO: `Push`, `Pop`, `Peek`. На пустых — `InvalidOperationException`, есть `Try...`. Все операции O(1). **`PriorityQueue`** выдаёт элемент с наименьшим приоритетом.
  **`LinkedList<T>`** — двусвязный список: вставка у известного узла O(1), индекса нет, нужен редко. **`SortedDictionary`/`SortedSet`** — деревья, O(log n), перебор по порядку; **`SortedList`** — массивы, экономнее по памяти.
  **Выбор**: индекс — `List`, ключ — `Dictionary`, уникальность — `HashSet`, порядок поступления — `Queue`, отмена — `Stack`. В параметрах — минимальный интерфейс: `IEnumerable<T>` для перебора, `IReadOnlyList<T>` для чтения по индексу; наружу отдают `IReadOnly...`.
```

::::

::::test

```quiz
id: test-hashset-contains-cost
type: choice
part: "HashSet: множество"
prompt: Почему HashSet<T>.Contains быстрее List<T>.Contains на больших наборах?
options:
  - "HashSet ищет по хешу за O(1), а List перебирает элементы за O(n)"
  - "HashSet хранит элементы отсортированными"
  - "List.Contains всегда бросает исключение на больших списках"
  - "HashSet хранит меньше элементов"
answer: 0
explain: |
  `HashSet` устроен как словарь без значений: хеш сразу указывает корзину.
```

```quiz
id: test-hashset-dedupe
type: output
part: "HashSet: множество"
prompt: Что выведет код?
code: |
  var emails = new[] { "a@x.ru", "b@x.ru", "a@x.ru" };
  var unique = new HashSet<string>(emails);
  Console.WriteLine(unique.Count);
answer: "2"
explain: |
  При создании из массива повторы отбрасываются.
```

```quiz
id: test-hashset-except
type: output
part: "HashSet: множество"
prompt: Что выведет код?
code: |
  var all = new HashSet<int> { 1, 2, 3, 4, 5 };
  var done = new HashSet<int> { 2, 4 };
  all.ExceptWith(done);
  Console.WriteLine(all.Count + done.Count);
answer: "5"
explain: |
  `ExceptWith` удаляет из `all` элементы `done`: остаются 1, 3, 5 — три элемента. `done` не меняется и содержит два. Итого 5.
```

```quiz
id: test-queue-fifo
type: choice
part: "Queue и Stack"
prompt: Что означает FIFO для очереди?
options:
  - "Первым добавлен — первым извлечён"
  - "Последним добавлен — первым извлечён"
  - "Извлекается элемент с наименьшим значением"
  - "Извлекается случайный элемент"
answer: 0
explain: |
  First in, first out — как очередь в магазине. Наоборот (LIFO) работает стек.
```

```quiz
id: test-stack-pop-empty
type: choice
part: "Queue и Stack"
prompt: Что произойдёт при вызове Pop у пустого Stack<int>?
options:
  - "Исключение InvalidOperationException"
  - "Вернётся 0"
  - "Вернётся null"
  - "Ошибка компиляции"
answer: 0
explain: |
  Брать из пустого стека нечего. Без исключения — `TryPop(out var value)`.
```

```quiz
id: test-stack-peek
type: output
part: "Queue и Stack"
prompt: Что выведет код?
code: |
  var history = new Stack<string>();
  history.Push("/home");
  history.Push("/catalog");
  history.Push("/cart");
  history.Pop();
  Console.WriteLine($"{history.Peek()} {history.Count}");
answer: "/catalog 2"
explain: |
  `Pop` убрал `/cart`, `Peek` показывает новый верхний элемент, не забирая его.
```

```quiz
id: test-priority-queue
type: output
part: "Queue и Stack"
prompt: |
  Что выведет код? `PriorityQueue.Dequeue` возвращает элемент с наименьшим приоритетом.
code: |
  var tasks = new PriorityQueue<string, int>();
  tasks.Enqueue("отчёт", 3);
  tasks.Enqueue("авария", 1);
  tasks.Enqueue("письмо", 2);
  Console.WriteLine(tasks.Dequeue());
answer: "авария"
explain: |
  У «аварии» приоритет 1 — наименьший, она выходит первой, хоть и добавлена второй.
```

```quiz
id: test-linkedlist-index
type: choice
part: "LinkedList и сортированные коллекции"
prompt: Чем LinkedList<T> уступает List<T>?
options:
  - "У него нет доступа по индексу, а узлы разбросаны по памяти, поэтому перебор медленнее"
  - "В него нельзя вставлять элементы в середину"
  - "Он не поддерживает foreach"
  - "Он хранит элементы как object"
answer: 0
explain: |
  Зато вставка и удаление рядом с известным узлом у него O(1) без сдвигов.
```

```quiz
id: test-sorted-set
type: output
part: "LinkedList и сортированные коллекции"
prompt: Что выведет код?
code: |
  var set = new SortedSet<int> { 5, 1, 4, 1, 3 };
  Console.WriteLine(string.Join(",", set));
answer: "1,3,4,5"
explain: |
  `SortedSet` хранит уникальные элементы по возрастанию: повтор 1 отброшен.
```

```quiz
id: test-sorted-complexity
type: choice
part: "LinkedList и сортированные коллекции"
prompt: Какова сложность поиска по ключу в SortedDictionary?
options:
  - "O(log n): ключи хранятся в сбалансированном дереве"
  - "O(1), как у Dictionary"
  - "O(n): ключи перебираются"
  - "O(n²)"
answer: 0
explain: |
  Порядок ключей стоит скорости: дерево медленнее хеш-таблицы, но позволяет перебирать ключи по возрастанию.
```

```quiz
id: test-param-interface
type: choice
part: "Как выбрать коллекцию"
prompt: Метод только суммирует переданные числа в цикле foreach. Какой тип параметра лучше?
options:
  - "IEnumerable<int>"
  - "List<int>"
  - "int[]"
  - "HashSet<int>"
answer: 0
explain: |
  Методу нужен только перебор, и `IEnumerable<int>` позволит передать массив, список или множество.
```

```quiz
id: test-readonly-exposure
type: choice
part: "Как выбрать коллекцию"
prompt: Класс хранит внутренний List<Item>. Как отдать его наружу, чтобы снаружи нельзя было добавлять элементы?
options:
  - "Объявить свойство с типом IReadOnlyList<Item>"
  - "Объявить свойство List<Item> без set"
  - "Объявить свойство с типом IList<Item>"
  - "Объявить свойство с типом ICollection<Item>"
answer: 0
explain: |
  `IList` и `ICollection` содержат `Add`, а свойство без `set` запрещает лишь заменить сам список.
```

```quiz
id: test-priority-heap
type: choice
part: "Как выбрать коллекцию"
level: middle
prompt: Как устроена PriorityQueue в .NET?
options:
  - "Как куча в массиве: Enqueue и Dequeue за O(log n)"
  - "Как отсортированный список: Dequeue за O(1), Enqueue за O(1)"
  - "Как хеш-таблица"
  - "Как связный список"
answer: 0
explain: |
  В корне кучи всегда элемент с минимальным приоритетом, а после извлечения куча восстанавливается за логарифм шагов.
```

::::
