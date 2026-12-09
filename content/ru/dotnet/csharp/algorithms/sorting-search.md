---
id: csharp.algorithms.sorting-search
title: Сортировка и бинарный поиск
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 5
requires: [csharp.algorithms.two-pointers]
quickCheck: [binsearch-steps, mid-overflow, sort-compare, stable-sort]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-guess
type: choice
prompt: Загадано число от 1 до 100. На каждую попытку отвечают «больше» или «меньше». Какой стратегией угадать быстрее всего?
options:
  - "Каждый раз называть середину оставшегося диапазона"
  - "Называть числа по порядку с 1"
  - "Называть случайные числа"
  - "Начинать со 100 и уменьшать на 1"
answer: 0
explain: |
  Середина отбрасывает половину вариантов. 100 → 50 → 25 → … — не больше 7 попыток. Это и есть бинарный поиск.
```

::::

::::part Сортировка

### Зачем знать, как сортировать

В рабочем коде вы почти всегда вызываете `Array.Sort`, `List.Sort` или `OrderBy`. Писать сортировку руками не придётся. Но на собеседовании спрашивают:

- какая у сортировки сложность и почему решение с ней не быстрее O(n log n);
- что такое устойчивая сортировка;
- как отсортировать по своему правилу;
- как устроены простые алгоритмы (пузырёк, вставки) и быстрые (быстрая сортировка, слиянием).

### Простые сортировки — O(n²)

**Пузырьком:** проходим по массиву и меняем соседей, если они стоят неправильно. После первого прохода самый большой элемент «всплывает» в конец. Повторяем n раз.

**Вставками:** берём элементы по одному и вставляем на нужное место в уже отсортированную левую часть — как раскладывают карты в руке. На почти отсортированных данных работает почти за O(n).

Обе — O(n²) в худшем случае и годятся только для маленьких массивов.

### Быстрые сортировки — O(n log n)

**Слиянием (merge sort):** делим массив пополам, сортируем каждую половину (рекурсивно), сливаем двумя указателями. Уровней деления — log n, на каждом уровне слияние стоит O(n). Всегда O(n log n), но нужна O(n) дополнительной памяти. Устойчивая.

**Быстрая (quicksort):** выбираем опорный элемент, раскладываем массив на «меньше опорного» и «больше», рекурсивно сортируем части. В среднем O(n log n), без лишней памяти. В худшем случае (неудачные опорные элементы) — O(n²).

**`Array.Sort` в .NET** использует **интроспективную сортировку**: быструю, которая переключается на пирамидальную (heapsort), если рекурсия слишком глубокая, и на вставки для маленьких кусков. Гарантированно O(n log n), но **неустойчивая**.

### Устойчивость

Сортировка **устойчивая** (stable), если элементы с равными ключами сохраняют исходный порядок. Пример: заказы отсортированы по времени, теперь сортируем их по клиенту. Устойчивая сортировка оставит заказы каждого клиента в хронологическом порядке.

- `Array.Sort`, `List.Sort` — **неустойчивые**;
- LINQ `OrderBy` / `ThenBy` — **устойчивые**.

### Свой порядок

```csharp
var people = new List<Person> { /* … */ };

// List.Sort с делегатом сравнения: отрицательное — a раньше b
people.Sort((a, b) => a.Age.CompareTo(b.Age));

// LINQ: новая последовательность, исходный список не меняется
var sorted = people
    .OrderByDescending(p => p.Age)  // сначала по возрасту, старшие первыми
    .ThenBy(p => p.Name)            // при равном возрасте — по имени
    .ToList();
```

Функция сравнения возвращает **отрицательное** число, если `a` должен идти раньше `b`, **ноль**, если они равны, и **положительное**, если позже. Удобнее всего вызывать `CompareTo` у ключа. Не пишите `a.Age - b.Age`: на больших числах вычитание переполняется, и знак получается неверным.

```quiz
id: sort-compare
type: output
prompt: Что выведет код?
code: |
  var words = new List<string> { "pear", "fig", "banana", "kiwi" };
  words.Sort((a, b) => a.Length.CompareTo(b.Length));
  Console.WriteLine(words[0] + " " + words[^1]);
answer: "fig banana"
explain: |
  Сравнение по длине: самое короткое слово «fig» (3) идёт первым, самое длинное «banana» (6) — последним.
variants:
  - code: |
      var nums = new List<int> { 5, 1, 4, 2 };
      nums.Sort((a, b) => b.CompareTo(a));
      Console.WriteLine(string.Join(",", nums));
    answer: "5,4,2,1"
    explain: |
      `b.CompareTo(a)` переворачивает порядок: сортировка по убыванию.
```

```quiz
id: stable-sort
type: choice
prompt: Список заказов отсортирован по времени. Его сортируют по клиенту и хотят, чтобы заказы каждого клиента остались в порядке времени. Что использовать?
options:
  - "OrderBy(o => o.Customer): LINQ-сортировка устойчивая"
  - "List.Sort по клиенту: она устойчивая"
  - "Array.Sort по клиенту"
  - "Любую: все сортировки сохраняют порядок равных"
answer: 0
explain: |
  `OrderBy` сохраняет исходный порядок элементов с равными ключами. `List.Sort` и `Array.Sort` этого не гарантируют.
variants:
  - prompt: Какая из сортировок гарантированно работает за O(n log n) в худшем случае и устойчива?
    options:
      - "Сортировка слиянием"
      - "Быстрая сортировка"
      - "Пузырьком"
      - "Вставками"
    answer: 0
    explain: |
      Быстрая в худшем случае O(n²), пузырёк и вставки — O(n²). Слияние всегда O(n log n) и не меняет порядок равных.
```

::::

::::part Бинарный поиск

### Поиск в отсортированном массиве

Поиск перебором — O(n). Если массив **отсортирован**, можно за O(log n): смотрим на средний элемент. Если он меньше искомого — искомое правее, левую половину отбрасываем. Если больше — отбрасываем правую. Каждый шаг уменьшает диапазон вдвое: в миллионе элементов хватит 20 шагов.

```csharp
static int BinarySearch(int[] a, int target)
{
    int lo = 0, hi = a.Length - 1;     // ищем в [lo, hi]
    while (lo <= hi)
    {
        int mid = lo + (hi - lo) / 2;  // середина без переполнения
        if (a[mid] == target)
            return mid;
        if (a[mid] < target)
            lo = mid + 1;              // искомое правее mid
        else
            hi = mid - 1;              // искомое левее mid
    }
    return -1;                         // не нашли
}
```

### Где ошибаются

Бинарный поиск короткий, но в нём легко ошибиться на единицу:

- **Условие цикла.** Диапазон `[lo, hi]` включает оба конца, поэтому цикл идёт, пока `lo <= hi`. С `lo < hi` последний оставшийся элемент не проверится.
- **Сдвиг границ.** `lo = mid + 1` и `hi = mid - 1`: `mid` уже проверен. Если написать `lo = mid`, при `lo + 1 == hi` цикл может зависнуть навсегда.
- **Середина.** `(lo + hi) / 2` переполняет `int`, когда индексы близки к `int.MaxValue`. Надёжно — `lo + (hi - lo) / 2`.

### Первый подходящий элемент

Часто нужно не «найти точное значение», а «найти **первый** элемент, не меньший `x`» (lower bound): место для вставки, первая запись не раньше даты, первый неудачный билд. Шаблон:

```csharp
static int LowerBound(int[] a, int x)
{
    int lo = 0, hi = a.Length;  // ответ в [lo, hi], hi — «нет такого»
    while (lo < hi)
    {
        int mid = lo + (hi - lo) / 2;
        if (a[mid] < x)
            lo = mid + 1;       // mid точно не ответ
        else
            hi = mid;           // mid может быть ответом
    }
    return lo;                  // первый индекс с a[i] >= x
}
```

Для `[1, 3, 3, 5]` и `x = 3` ответ 1 (первая тройка), для `x = 4` — 3, для `x = 9` — 4 (длина массива: подходящего элемента нет).

### Поиск по ответу

Бинарный поиск работает не только по массиву, а по любому **монотонному условию**: «да, да, да, нет, нет» или «нет, нет, да, да». Пример: целая часть квадратного корня из `n` — наибольшее `k`, для которого `k * k <= n`. Перебирать `k` подряд — O(√n), а бинарным поиском по `k` в диапазоне `[0, n]` — O(log n).

### Готовые методы

- `Array.BinarySearch(a, x)` и `list.BinarySearch(x)` — индекс найденного элемента. Если элемента нет, возвращают **отрицательное** число: побитовое дополнение `~index` места, куда его можно вставить.
- `SortedSet<T>`, `SortedDictionary` — поиск O(log n) без ручной сортировки.

Бинарный поиск по неотсортированному массиву даёт мусор, а сортировка ради одного поиска (O(n log n)) хуже простого перебора (O(n)). Сортировать стоит, когда поисков много.

```quiz
id: binsearch-steps
type: output
prompt: Что выведет код?
code: |
  var a = new[] { 1, 3, 5, 7, 9, 11, 13 };
  int lo = 0, hi = a.Length - 1, steps = 0, target = 11;
  while (lo <= hi)
  {
      steps++;
      int mid = lo + (hi - lo) / 2;
      if (a[mid] == target) break;
      if (a[mid] < target) lo = mid + 1; else hi = mid - 1;
  }
  Console.WriteLine(steps);
answer: "2"
explain: |
  mid = 3 (7 < 11) → lo = 4. mid = 5 (11) — найдено на втором шаге.
variants:
  - code: |
      var a = new[] { 1, 3, 5, 7, 9, 11, 13 };
      int lo = 0, hi = a.Length - 1, steps = 0, target = 4;
      while (lo <= hi)
      {
          steps++;
          int mid = lo + (hi - lo) / 2;
          if (a[mid] == target) break;
          if (a[mid] < target) lo = mid + 1; else hi = mid - 1;
      }
      Console.WriteLine($"{steps} {lo}");
    answer: "3 2"
    explain: |
      mid = 3 (7 > 4) → hi = 2. mid = 1 (3 < 4) → lo = 2. mid = 2 (5 > 4) → hi = 1, цикл закончен. Числа 4 нет, lo = 2 — место, куда его можно вставить.
```

```quiz
id: mid-overflow
type: choice
prompt: Почему середину считают как lo + (hi − lo) / 2, а не (lo + hi) / 2?
options:
  - "lo + hi может переполнить int на очень больших индексах, а разность — нет"
  - "Так середина получается точнее"
  - "(lo + hi) / 2 не компилируется"
  - "Чтобы округлять вверх"
answer: 0
explain: |
  Математически это одно и то же, но сумма двух больших int выходит за `int.MaxValue` и становится отрицательной.
variants:
  - prompt: Почему в бинарном поиске по диапазону [lo, hi] условие цикла — lo <= hi, а не lo < hi?
    options:
      - "Когда lo == hi, в диапазоне остался один непроверенный элемент"
      - "lo < hi приводит к выходу за границы массива"
      - "Это одно и то же"
      - "Чтобы цикл выполнился хотя бы раз"
    answer: 0
    explain: |
      С `lo < hi` последний оставшийся элемент не проверяется, и поиск может не найти существующее значение.
```

```quiz
id: array-binsearch
type: output
prompt: Что выведет код?
code: |
  var a = new[] { 10, 20, 30, 40 };
  int found = Array.BinarySearch(a, 30);
  int missing = Array.BinarySearch(a, 25);
  Console.WriteLine($"{found} {~missing}");
answer: "2 2"
explain: |
  30 найдено по индексу 2. 25 нет: метод вернул отрицательное число, а `~missing` даёт место вставки — индекс 2, перед 30.
```

:::level middle

### Сложность сортировки сравнениями

Любая сортировка, которая только **сравнивает** элементы, в худшем случае делает не меньше порядка n log n сравнений. Поэтому O(n log n) — предел для `Array.Sort` и `OrderBy`. Быстрее можно, только если пользоваться свойствами данных: **сортировка подсчётом** для небольшого диапазона целых чисел работает за O(n + k), где k — размер диапазона.

### Частичная сортировка

Нужны только k наименьших элементов? Полная сортировка — O(n log n). `PriorityQueue<TElement, TPriority>` на k элементов даёт O(n log k). В .NET 9+ есть и `Order()`/`Take(k)`, но под капотом LINQ всё равно может сортировать больше, чем нужно.

```quiz
id: counting-sort
type: choice
level: middle
prompt: Как отсортировать миллион оценок от 1 до 5 быстрее, чем за O(n log n)?
options:
  - "Подсчётом: посчитать, сколько раз встречается каждая оценка, и выписать их по порядку — O(n)"
  - "Быстрой сортировкой"
  - "Бинарным поиском"
  - "Это невозможно: сортировка всегда O(n log n)"
answer: 0
explain: |
  Предел n log n касается сортировок сравнениями. Подсчёт пользуется тем, что различных значений всего пять.
```

:::

::::

::::practice

```quiz
id: binsearch-task
type: code
lang: csharp
prompt: |
  Допишите метод `IndexOf`: массив отсортирован по возрастанию, верните индекс `target` или `-1`, если его нет. Реализуйте бинарный поиск сами, без `Array.BinarySearch`. Тест выполняет 10 000 поисков в массиве из 100 000 элементов — перебор не уложится в лимит.
starter: |
  public static class Search
  {
      public static int IndexOf(int[] a, int target)
      {
      }
  }
tests: |
  var a = new[] { 1, 3, 5, 7, 9 };
  Assert.Equal(0, Search.IndexOf(a, 1));
  Assert.Equal(4, Search.IndexOf(a, 9));
  Assert.Equal(2, Search.IndexOf(a, 5));
  Assert.Equal(-1, Search.IndexOf(a, 4));
  Assert.Equal(-1, Search.IndexOf(a, 10));
  Assert.Equal(-1, Search.IndexOf(new int[0], 1));
  var big = Enumerable.Range(0, 100_000).Select(x => x * 2).ToArray();
  int hits = 0;
  for (int i = 0; i < 1_000_000; i += 100)
      if (Search.IndexOf(big, i) >= 0) hits++;
  Assert.Equal(2_000, hits);
solution: |
  public static class Search
  {
      public static int IndexOf(int[] a, int target)
      {
          int lo = 0, hi = a.Length - 1;
          while (lo <= hi)
          {
              int mid = lo + (hi - lo) / 2;
              if (a[mid] == target)
                  return mid;
              if (a[mid] < target)
                  lo = mid + 1;
              else
                  hi = mid - 1;
          }
          return -1;
      }
  }
explain: |
  Диапазон `[lo, hi]` сужается вдвое на каждом шаге. `mid` уже проверен, поэтому границы сдвигаются за него: `mid + 1` и `mid - 1`.
variants:
  - prompt: |
      Допишите метод `LowerBound`: массив отсортирован по возрастанию (могут быть повторы), верните индекс **первого** элемента, который не меньше `x`. Если такого нет — длину массива. Нужен бинарный поиск за O(log n).
    starter: |
      public static class Search
      {
          public static int LowerBound(int[] a, int x)
          {
          }
      }
    tests: |
      var a = new[] { 1, 3, 3, 3, 5 };
      Assert.Equal(1, Search.LowerBound(a, 3));
      Assert.Equal(0, Search.LowerBound(a, 0));
      Assert.Equal(4, Search.LowerBound(a, 4));
      Assert.Equal(5, Search.LowerBound(a, 6));
      Assert.Equal(0, Search.LowerBound(new int[0], 1));
      var big = Enumerable.Range(0, 100_000).ToArray();
      long sum = 0;
      for (int i = 0; i < 10_000; i++)
          sum += Search.LowerBound(big, 99_999);
      Assert.Equal(99_999L * 10_000, sum);
    solution: |
      public static class Search
      {
          public static int LowerBound(int[] a, int x)
          {
              int lo = 0, hi = a.Length;
              while (lo < hi)
              {
                  int mid = lo + (hi - lo) / 2;
                  if (a[mid] < x)
                      lo = mid + 1;
                  else
                      hi = mid;
              }
              return lo;
          }
      }
    explain: |
      Если `a[mid] < x`, ответ правее `mid`. Иначе `mid` может быть ответом, поэтому `hi = mid`, а не `mid - 1`. Диапазон `[lo, hi)` сходится к первому подходящему индексу.
```

```quiz
id: sqrt-task
type: code
lang: csharp
prompt: |
  Допишите метод `IntSqrt`: он возвращает целую часть квадратного корня из `n` (`n >= 0`) — наибольшее `k`, для которого `k * k <= n`. `Math.Sqrt` не используйте: найдите `k` бинарным поиском по ответу. Считайте квадрат в `long`, чтобы не было переполнения.
starter: |
  public static class Roots
  {
      public static int IntSqrt(int n)
      {
      }
  }
tests: |
  Assert.Equal(0, Roots.IntSqrt(0));
  Assert.Equal(1, Roots.IntSqrt(1));
  Assert.Equal(2, Roots.IntSqrt(8));
  Assert.Equal(3, Roots.IntSqrt(9));
  Assert.Equal(46_340, Roots.IntSqrt(int.MaxValue));
  long total = 0;
  for (int i = 0; i < 10_000; i++)
      total += Roots.IntSqrt(2_000_000_000);
  Assert.Equal(44_721L * 10_000, total);
solution: |
  public static class Roots
  {
      public static int IntSqrt(int n)
      {
          int lo = 0, hi = n;
          while (lo < hi)
          {
              int mid = lo + (hi - lo) / 2 + 1;
              if ((long)mid * mid <= n)
                  lo = mid;
              else
                  hi = mid - 1;
          }
          return lo;
      }
  }
explain: |
  Условие `k * k <= n` монотонно: «да» для маленьких k и «нет» для больших. Ищем последнее «да». Раз `lo = mid`, середину сдвигаем вверх (`+ 1`), иначе при `hi = lo + 1` цикл зависнет. Писать `(hi - lo + 1) / 2` нельзя: при `hi = int.MaxValue` сумма переполнится. Примерно 31 шаг вместо десятков тысяч.
variants:
  - prompt: |
      Допишите метод `SortPeople`: он возвращает **новый** список людей, отсортированный по возрасту по убыванию, а при равном возрасте — по имени по алфавиту (сравнение `string.CompareOrdinal`). Исходный список не меняйте.
    starter: |
      public record Person(string Name, int Age);

      public static class People
      {
          public static List<Person> SortPeople(List<Person> people)
          {
          }
      }
    tests: |
      var src = new List<Person> { new("Bob", 30), new("Ann", 25), new("Cid", 30), new("Al", 25) };
      var sorted = People.SortPeople(src);
      Assert.Equal(new List<string> { "Bob", "Cid", "Al", "Ann" }, sorted.Select(p => p.Name).ToList());
      Assert.Equal("Bob", src[0].Name);
      Assert.Equal("Ann", src[1].Name);
      Assert.Equal(0, People.SortPeople(new List<Person>()).Count);
    solution: |
      public record Person(string Name, int Age);

      public static class People
      {
          public static List<Person> SortPeople(List<Person> people)
          {
              return people
                  .OrderByDescending(p => p.Age)
                  .ThenBy(p => p.Name, StringComparer.Ordinal)
                  .ToList();
          }
      }
    explain: |
      `OrderByDescending` задаёт главный ключ, `ThenBy` — второй, для равных по первому. LINQ создаёт новую последовательность и не трогает исходный список, в отличие от `List.Sort`.
```

::::

::::traps

- **Решение с сортировкой не быстрее O(n log n).** Сортировать ради одного поиска невыгодно.
- **`Array.Sort` и `List.Sort` неустойчивы**, `OrderBy`/`ThenBy` устойчивы.
- **Сравнение через `CompareTo`**, не через вычитание `a - b` (переполнение).
- **Бинарный поиск только по отсортированным данным.**
- **`[lo, hi]` — цикл `lo <= hi`, сдвиги `mid ± 1`.** `[lo, hi)` — цикл `lo < hi`, `hi = mid`.
- **Середина** — `lo + (hi - lo) / 2`; при `lo = mid` округляйте вверх, иначе цикл зависнет.
- **`Array.BinarySearch` для отсутствующего элемента** возвращает отрицательное `~место_вставки`.
- **Поиск по ответу** работает для любого монотонного условия.

::::

::::summary

```quiz
id: sorting-search-recall
type: recall
prompt: Что нужно знать о сортировке и бинарном поиске?
answer: |
  **Сортировки:** пузырёк и вставки — O(n²) (вставки быстры на почти отсортированных); слиянием — всегда O(n log n), O(n) памяти, устойчивая; быстрая — O(n log n) в среднем, O(n²) в худшем. `Array.Sort`/`List.Sort` — интроспективная, O(n log n), **неустойчивая**; `OrderBy`/`ThenBy` — **устойчивая**, новая последовательность.
  **Свой порядок:** `Sort((a, b) => a.X.CompareTo(b.X))` (минус — a раньше), не вычитанием; `OrderByDescending(...).ThenBy(...)`.
  **Бинарный поиск:** только по отсортированным данным, O(log n). `[lo, hi]`, `while (lo <= hi)`, `mid = lo + (hi − lo) / 2`, `lo = mid + 1` / `hi = mid − 1`.
  **Lower bound:** `[lo, hi)`, `hi = a.Length`, `while (lo < hi)`, `a[mid] < x ? lo = mid + 1 : hi = mid`.
  **Поиск по ответу:** монотонное условие (целый корень), при `lo = mid` округлять середину вверх.
  **Готовое:** `Array.BinarySearch` (нет элемента → `~место`), `SortedSet`.
  **Middle:** предел n log n для сортировок сравнениями; подсчётом — O(n + k); k наименьших — `PriorityQueue`, O(n log k).
```

::::

::::test

```quiz
id: test-sort-cost
type: choice
part: "Сортировка"
prompt: Какая сложность у Array.Sort в .NET?
options:
  - "O(n log n)"
  - "O(n)"
  - "O(n²)"
  - "O(log n)"
answer: 0
explain: |
  Интроспективная сортировка гарантирует O(n log n) даже в худшем случае: при глубокой рекурсии она переключается на пирамидальную.
```

```quiz
id: test-stable
type: choice
part: "Сортировка"
prompt: Что значит, что сортировка устойчивая?
options:
  - "Элементы с равными ключами сохраняют исходный относительный порядок"
  - "Сортировка не бросает исключений"
  - "Она всегда работает за O(n log n)"
  - "Она не выделяет память"
answer: 0
explain: |
  Например, заказы одного клиента после сортировки по клиенту остаются в том порядке, в котором были.
```

```quiz
id: test-which-stable
type: multi
part: "Сортировка"
prompt: Какие способы сортировки в .NET устойчивые?
options:
  - "Enumerable.OrderBy"
  - "OrderBy(...).ThenBy(...)"
  - "List<T>.Sort"
  - "Array.Sort"
answer: [0, 1]
explain: |
  LINQ-сортировка устойчивая. `List.Sort` и `Array.Sort` используют интроспективную сортировку, она неустойчивая.
```

```quiz
id: test-compare-sign
type: output
part: "Сортировка"
prompt: Что выведет код?
code: |
  var a = new List<int> { 3, 10, 1 };
  a.Sort((x, y) => y.CompareTo(x));
  var b = new List<string> { "b", "C", "a" };
  b.Sort(string.CompareOrdinal);
  Console.WriteLine($"{a[0]} {string.Join("", b)}");
answer: "10 Cab"
explain: |
  `y.CompareTo(x)` сортирует по убыванию — первым 10. Порядковое сравнение сравнивает коды символов, а заглавная C (67) меньше строчных a (97) и b (98).
```

```quiz
id: test-subtract-bug
type: find-bug
part: "Сортировка"
prompt: Сортировка иногда ставит большие числа раньше маленьких. В какой строке ошибка?
code: |
  var nums = new List<int> { int.MaxValue, -10, 5 };
  nums.Sort((a, b) => a - b);
  Console.WriteLine(string.Join(",", nums));
answer: 2
explain: |
  `int.MaxValue - (-10)` переполняется и становится отрицательным, поэтому сравнение «думает», что MaxValue меньше −10. Нужно `a.CompareTo(b)`.
```

```quiz
id: test-quick-worst
type: choice
part: "Сортировка"
prompt: Почему быстрая сортировка в худшем случае работает за O(n²)?
options:
  - "Если опорный элемент каждый раз оказывается крайним, части получаются размером 0 и n − 1"
  - "Она сравнивает каждую пару элементов дважды"
  - "Она копирует массив на каждом шаге"
  - "Это не так, она всегда O(n log n)"
answer: 0
explain: |
  Вместо деления пополам каждый шаг отщепляет один элемент: уровней рекурсии n, на каждом — O(n) работы.
```

```quiz
id: test-bs-requires
type: choice
part: "Бинарный поиск"
prompt: Какое условие нужно для бинарного поиска?
options:
  - "Данные отсортированы (или условие поиска монотонно)"
  - "Массив без повторов"
  - "Длина массива — степень двойки"
  - "Элементы — целые числа"
answer: 0
explain: |
  Решение отбросить половину опирается на порядок. Повторы допустимы, длина и тип значения не важны.
```

```quiz
id: test-bs-steps
type: choice
part: "Бинарный поиск"
prompt: Сколько шагов максимум нужно бинарному поиску в отсортированном массиве из 1 000 элементов?
options:
  - "Около 10"
  - "Около 100"
  - "Около 500"
  - "1 000"
answer: 0
explain: |
  2¹⁰ = 1024, значит, 10 делений пополам хватит.
```

```quiz
id: test-bs-hang
type: find-bug
part: "Бинарный поиск"
prompt: Бинарный поиск иногда зацикливается. В какой строке ошибка?
code: |
  static int Find(int[] a, int t)
  {
      int lo = 0, hi = a.Length - 1;
      while (lo <= hi)
      {
          int mid = lo + (hi - lo) / 2;
          if (a[mid] == t) return mid;
          if (a[mid] < t) lo = mid; else hi = mid - 1;
      }
      return -1;
  }
answer: 8
explain: |
  При `lo = mid` и `hi = lo + 1` середина равна `lo`, и диапазон перестаёт сужаться. `mid` уже проверен, нужно `lo = mid + 1`.
```

```quiz
id: test-lower-bound
type: output
part: "Бинарный поиск"
prompt: Что выведет код?
code: |
  var a = new[] { 2, 4, 4, 4, 8 };
  int lo = 0, hi = a.Length, x = 4;
  while (lo < hi)
  {
      int mid = lo + (hi - lo) / 2;
      if (a[mid] < x) lo = mid + 1; else hi = mid;
  }
  Console.WriteLine(lo);
answer: "1"
explain: |
  Lower bound находит первый элемент не меньше 4 — первую четвёрку, индекс 1.
variants:
  - code: |
      var a = new[] { 2, 4, 4, 4, 8 };
      int lo = 0, hi = a.Length, x = 5;
      while (lo < hi)
      {
          int mid = lo + (hi - lo) / 2;
          if (a[mid] < x) lo = mid + 1; else hi = mid;
      }
      Console.WriteLine(lo);
    answer: "4"
    explain: |
      Первый элемент не меньше 5 — восьмёрка с индексом 4.
```

```quiz
id: test-bs-negative
type: choice
part: "Бинарный поиск"
prompt: Что возвращает Array.BinarySearch, если элемента в массиве нет?
options:
  - "Отрицательное число — побитовое дополнение индекса, куда элемент можно вставить"
  - "−1 всегда"
  - "Длину массива"
  - "Бросает исключение"
answer: 0
explain: |
  `~result` даёт место вставки, и по нему можно вставить элемент, не нарушив порядок.
```

```quiz
id: test-counting
type: choice
part: "Бинарный поиск"
level: middle
prompt: Почему сортировки сравнениями не бывают быстрее O(n log n) в худшем случае, а сортировка подсчётом бывает?
options:
  - "Сравнениями нужно различить все перестановки, на это уходит порядка n log n сравнений; подсчёт не сравнивает, а пользуется малым диапазоном значений"
  - "Подсчёт использует несколько потоков"
  - "Подсчёт работает только с отсортированными данными"
  - "Это не так, подсчёт тоже O(n log n)"
answer: 0
explain: |
  Подсчёт работает за O(n + k), но только если значения — целые из небольшого диапазона размера k.
```

```quiz
id: test-k-smallest
type: choice
part: "Бинарный поиск"
level: middle
prompt: Нужно найти 10 наименьших чисел из миллиона. Что эффективнее полной сортировки?
options:
  - "PriorityQueue на 10 элементов — O(n log k)"
  - "Бинарный поиск по неотсортированному массиву"
  - "Сортировка пузырьком"
  - "Ничего, полная сортировка всегда лучше"
answer: 0
explain: |
  Очередь с приоритетом хранит только k лучших кандидатов, и каждая операция стоит O(log k), а не O(log n).
```

::::
