---
id: csharp.algorithms.hashing
title: Хеш-таблицы в задачах
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 3
requires: [csharp.algorithms.arrays-strings, csharp.collections.dictionary]
quickCheck: [two-sum-idea, group-key, seen-set, freq-out]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-seen
type: output
prompt: Что выведет код?
code: |
  var seen = new HashSet<int>();
  foreach (var x in new[] { 4, 7, 4, 1, 7 })
      if (!seen.Add(x))
          Console.Write(x + " ");
answer: "4 7"
explain: |
  `Add` возвращает `false`, если элемент уже есть в наборе. Повторно встретились 4 и 7.
variants:
  - code: |
      var seen = new HashSet<string>();
      foreach (var w in new[] { "a", "b", "a", "a" })
          if (!seen.Add(w))
              Console.Write(w + " ");
    answer: "a a"
    explain: |
      «a» добавлено на первом шаге, а на третьем и четвёртом `Add` возвращает `false`. Каждый повтор печатается.
```

::::

::::part Приём «запомни, что видел»

### Квадрат превращается в линию

Многие задачи решаются «в лоб» двумя вложенными циклами: для каждого элемента ищем пару среди остальных. Это O(n²). Почти всегда такую задачу можно ускорить до O(n), если **запоминать уже просмотренные элементы** в `HashSet` или `Dictionary`: проверка «видели ли мы это?» стоит O(1).

Это самый частый приём на собеседованиях. Если вы написали два вложенных цикла, первый вопрос к себе: «А что, если хранить просмотренное в хеш-таблице?»

### Классика: две суммы

Задача: в массиве найти два элемента, сумма которых равна `target`, и вернуть их индексы.

**В лоб:** перебрать все пары `i < j` — O(n²).

**С хеш-таблицей:** идём слева направо. Для текущего `a[i]` нам нужна пара `target - a[i]`. Если такое число уже встречалось — ответ найден. Если нет — запоминаем `a[i]` и его индекс.

```csharp
static (int, int) TwoSum(int[] a, int target)
{
    var indexOf = new Dictionary<int, int>();  // число → индекс
    for (int i = 0; i < a.Length; i++)
    {
        int need = target - a[i];
        if (indexOf.TryGetValue(need, out int j))
            return (j, i);                     // пара найдена
        indexOf[a[i]] = i;                     // запомнили текущее
    }
    return (-1, -1);                           // пары нет
}
```

Шаг за шагом для `a = [2, 7, 11, 15]`, `target = 9`:

1. `i = 0`, нужно 7 — его нет. Запоминаем `2 → 0`.
2. `i = 1`, нужно 2 — есть, индекс 0. Ответ `(0, 1)`.

Важно: сначала проверяем, потом добавляем. Иначе элемент найдёт сам себя (для `target = 4` и `a[i] = 2`).

### Set или Dictionary

- нужно знать только «было или нет» — `HashSet<T>`;
- нужно что-то помнить о каждом элементе (индекс, количество, список) — `Dictionary<TKey, TValue>`.

### Цена приёма

Время падает с O(n²) до O(n), но появляется O(n) дополнительной памяти. Это обычный обмен памяти на время, и на собеседовании его стоит назвать вслух.

```quiz
id: two-sum-idea
type: choice
prompt: Как найти в массиве два числа с суммой target за O(n)?
options:
  - "Идти по массиву и для каждого a[i] проверять, есть ли target − a[i] среди уже просмотренных, храня их в Dictionary"
  - "Перебрать все пары двумя вложенными циклами"
  - "Для каждого элемента вызвать Array.IndexOf(target − a[i])"
  - "Отсортировать массив и взять два последних элемента"
answer: 0
explain: |
  Проверка в словаре — O(1), проход — O(n). `IndexOf` внутри цикла — снова O(n²).
variants:
  - prompt: Как за O(n) проверить, есть ли в массиве повторяющийся элемент?
    options:
      - "Добавлять элементы в HashSet и проверять результат Add"
      - "Для каждого элемента вызвать Contains у массива"
      - "Сравнить каждый элемент со всеми остальными"
      - "Посчитать сумму элементов"
    answer: 0
    explain: |
      `HashSet.Add` возвращает `false` для уже добавленного элемента — это и есть повтор. O(n) по времени и памяти.
```

```quiz
id: seen-set
type: output
prompt: Что выведет код?
code: |
  var a = new[] { 3, 5, 2, 8 };
  int target = 10;
  var indexOf = new Dictionary<int, int>();
  for (int i = 0; i < a.Length; i++)
  {
      if (indexOf.TryGetValue(target - a[i], out int j))
      {
          Console.WriteLine($"{j} {i}");
          break;
      }
      indexOf[a[i]] = i;
  }
answer: "2 3"
explain: |
  На шаге с 8 (индекс 3) нужна пара 2, и она уже запомнена с индексом 2. Пара 5 + 5 не подходит: пятёрка в массиве одна, а проверка идёт до добавления.
variants:
  - code: |
      var a = new[] { 1, 4, 6, 3 };
      int target = 7;
      var indexOf = new Dictionary<int, int>();
      for (int i = 0; i < a.Length; i++)
      {
          if (indexOf.TryGetValue(target - a[i], out int j))
          {
              Console.WriteLine($"{j} {i}");
              break;
          }
          indexOf[a[i]] = i;
      }
    answer: "0 2"
    explain: |
      На шаге с 6 (индекс 2) нужна пара 1, она запомнена с индексом 0. Пара 4 + 3 тоже подходит, но встречается позже.
```

::::

::::part Подсчёт и группировка

### Словарь-счётчик

Вторая большая группа задач — **частоты**: какое слово встречается чаще всего, сколько раз каждый символ, есть ли элемент, который встречается больше n/2 раз.

```csharp
var freq = new Dictionary<string, int>();
foreach (var w in words)
    freq[w] = freq.GetValueOrDefault(w) + 1;  // нет ключа → 0
```

`GetValueOrDefault` возвращает 0 для отсутствующего ключа, поэтому отдельная проверка `ContainsKey` не нужна. Через LINQ то же самое пишут как `words.GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count())` или `words.CountBy(w => w)` (.NET 9+).

После подсчёта самый частый элемент ищут одним проходом по словарю или через `MaxBy(p => p.Value)`.

### Группировка по ключу

Задача: сгруппировать слова-анаграммы: `["eat", "tea", "tan", "ate", "nat"]` → `[["eat", "tea", "ate"], ["tan", "nat"]]`.

Идея: придумать **ключ**, одинаковый для всех слов одной группы. Для анаграмм это отсортированные буквы: «eat», «tea», «ate» → «aet».

```csharp
var groups = new Dictionary<string, List<string>>();
foreach (var w in words)
{
    var chars = w.ToCharArray();
    Array.Sort(chars);
    var key = new string(chars);  // "tea" → "aet"

    if (!groups.TryGetValue(key, out var list))
    {
        list = new List<string>();
        groups[key] = list;  // первая встреча ключа
    }
    list.Add(w);
}
```

Шаблон «найти список по ключу, а если нет — создать» встречается постоянно. Через LINQ: `words.GroupBy(KeyOf)`.

### Хороший ключ

Ключ должен быть **одинаковым** для элементов одной группы и **разным** для разных. Примеры:

- анаграммы — отсортированные буквы;
- «одинаковые без учёта регистра» — `s.ToLowerInvariant()` или словарь с `StringComparer.OrdinalIgnoreCase`;
- точки на одной горизонтали — координата `y`;
- составной ключ — кортеж `(x, y)` или `record`: у них уже есть правильные `Equals` и `GetHashCode`.

Изменяемый объект в роли ключа опасен: если поля поменялись после добавления, хеш другой, и словарь его «потеряет».

```quiz
id: freq-out
type: output
prompt: Что выведет код?
code: |
  var freq = new Dictionary<string, int>();
  foreach (var w in "to be or not to be".Split(' '))
      freq[w] = freq.GetValueOrDefault(w) + 1;
  Console.WriteLine($"{freq["to"]} {freq["be"]} {freq.Count}");
answer: "2 2 4"
explain: |
  «to» и «be» встречаются по два раза. Различных слов четыре: to, be, or, not.
variants:
  - code: |
      var freq = new Dictionary<char, int>();
      foreach (var c in "mississippi")
          freq[c] = freq.GetValueOrDefault(c) + 1;
      var top = freq.MaxBy(p => p.Value);
      Console.WriteLine($"{top.Key} {freq['p']}");
    answer: "i 2"
    explain: |
      i и s встречаются по 4 раза. `MaxBy` возвращает первый элемент с наибольшим значением, а i встретилась раньше s, поэтому раньше попала в словарь. p — два раза.
```

```quiz
id: group-key
type: choice
prompt: Каким ключом группировать слова, чтобы анаграммы оказались в одной группе?
options:
  - "Строкой из отсортированных букв слова"
  - "Длиной слова"
  - "Первой буквой слова"
  - "Хеш-кодом слова"
answer: 0
explain: |
  У анаграмм одинаковый набор букв, значит, одинаковая отсортированная строка. Длина и первая буква совпадают и у слов, которые не анаграммы.
variants:
  - prompt: Каким ключом группировать email-адреса, чтобы адреса, отличающиеся только регистром, попали в одну группу?
    options:
      - "email.ToLowerInvariant()"
      - "email.Length"
      - "email.GetHashCode()"
      - "email[0]"
    answer: 0
    explain: |
      Нижний регистр одинаков у всех вариантов написания. Ещё вариант — словарь со `StringComparer.OrdinalIgnoreCase`.
```

```quiz
id: mutable-key
type: choice
prompt: Почему опасно менять поля объекта, который уже лежит ключом в Dictionary?
options:
  - "Хеш-код изменится, и словарь будет искать ключ не в той корзине — элемент станет «потерянным»"
  - "Dictionary запрещает изменять объекты и бросит исключение"
  - "Словарь автоматически создаст копию ключа"
  - "Ничего не произойдёт, словарь пересчитает хеш"
answer: 0
explain: |
  Словарь запоминает корзину по хешу на момент добавления. После изменения полей поиск считает новый хеш и ищет в другом месте.
```

:::level middle

### Сумма подмассива через префиксы и словарь

Задача: сколько непрерывных подмассивов имеют сумму `k`? Идея объединяет префиксные суммы и словарь: сумма отрезка `(j, i]` равна `prefix[i] − prefix[j]`. Значит, на шаге `i` нужно знать, **сколько раз** раньше встречалась префиксная сумма `prefix[i] − k`.

```csharp
var seen = new Dictionary<long, int> { [0] = 1 };  // пустой префикс
long prefix = 0;
int count = 0;
foreach (var x in a)
{
    prefix += x;
    count += seen.GetValueOrDefault(prefix - k);
    seen[prefix] = seen.GetValueOrDefault(prefix) + 1;
}
```

O(n) вместо O(n²) и работает с отрицательными числами, где скользящее окно не годится.

### Свой компаратор

`new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)` — ключи без учёта регистра без лишних строк `ToLower`. Для своих правил равенства реализуют `IEqualityComparer<T>` и передают в конструктор словаря, `HashSet` или в `Distinct`, `GroupBy`.

```quiz
id: subarray-k
type: choice
level: middle
prompt: Зачем в задаче о подмассивах с суммой k словарь заранее содержит запись [0] = 1?
options:
  - "Чтобы учесть подмассивы, которые начинаются с первого элемента: их сумма равна самому префиксу"
  - "Чтобы словарь не был пустым и не бросал исключение"
  - "Это ускоряет поиск в словаре"
  - "Чтобы исключить отрицательные числа"
answer: 0
explain: |
  Если префикс сам равен k, нужна «предыдущая» сумма 0 — пустой префикс до начала массива.
```

:::

::::

::::practice

```quiz
id: two-sum-task
type: code
lang: csharp
prompt: |
  Допишите метод `TwoSum`: он возвращает индексы `(i, j)`, где `i < j` и `a[i] + a[j] == target`. Если подходящих пар несколько, верните пару с наименьшим `j`. Если пары нет — `(-1, -1)`. Решение за O(n): тест использует массив из 100 000 элементов.
starter: |
  public static class Pairs
  {
      public static (int, int) TwoSum(int[] a, int target)
      {
      }
  }
tests: |
  Assert.Equal((0, 1), Pairs.TwoSum(new[] { 2, 7, 11, 15 }, 9));
  Assert.Equal((1, 2), Pairs.TwoSum(new[] { 3, 2, 4 }, 6));
  Assert.Equal((0, 1), Pairs.TwoSum(new[] { 3, 3 }, 6));
  Assert.Equal((-1, -1), Pairs.TwoSum(new[] { 1, 2 }, 10));
  var big = Enumerable.Range(0, 100_000).ToArray();
  Assert.Equal((99_997, 99_998), Pairs.TwoSum(big, 199_995));
solution: |
  public static class Pairs
  {
      public static (int, int) TwoSum(int[] a, int target)
      {
          var indexOf = new Dictionary<int, int>();
          for (int i = 0; i < a.Length; i++)
          {
              if (indexOf.TryGetValue(target - a[i], out int j))
                  return (j, i);
              indexOf.TryAdd(a[i], i);
          }
          return (-1, -1);
      }
  }
explain: |
  Для каждого элемента проверяется, встречалась ли нужная пара раньше. Проверка идёт до добавления, поэтому элемент не находит сам себя. `TryAdd` сохраняет первый индекс повторяющегося числа.
variants:
  - prompt: |
      Допишите метод `MostFrequent`: он возвращает слово, которое встречается в массиве чаще всего. Если таких несколько, верните то, что встретилось раньше. Сравнение без учёта регистра, результат — в нижнем регистре.
    starter: |
      public static class Words
      {
          public static string MostFrequent(string[] words)
          {
          }
      }
    tests: |
      Assert.Equal("b", Words.MostFrequent(new[] { "a", "b", "B", "a", "b" }));
      Assert.Equal("x", Words.MostFrequent(new[] { "x", "y" }));
      Assert.Equal("cat", Words.MostFrequent(new[] { "Cat", "dog", "CAT", "Dog" }));
    solution: |
      public static class Words
      {
          public static string MostFrequent(string[] words)
          {
              var freq = new Dictionary<string, int>();
              string best = "";
              int bestCount = 0;
              foreach (var raw in words)
              {
                  var w = raw.ToLowerInvariant();
                  int c = freq.GetValueOrDefault(w) + 1;
                  freq[w] = c;
                  if (c > bestCount)
                  {
                      best = w;
                      bestCount = c;
                  }
              }
              return best;
          }
      }
    explain: |
      Счётчик обновляется и сразу сравнивается с лучшим. Строгое `>` не даёт позднему слову с тем же числом повторов перебить того, кто первым достиг этого числа.
```

```quiz
id: group-task
type: code
lang: csharp
prompt: |
  Допишите метод `GroupAnagrams`: он группирует слова-анаграммы. Группы идут в порядке первого появления, слова внутри группы — в исходном порядке.
starter: |
  public static class Words
  {
      public static List<List<string>> GroupAnagrams(string[] words)
      {
      }
  }
tests: |
  var g = Words.GroupAnagrams(new[] { "eat", "tea", "tan", "ate", "nat", "bat" });
  Assert.Equal(3, g.Count);
  Assert.Equal(new List<string> { "eat", "tea", "ate" }, g[0]);
  Assert.Equal(new List<string> { "tan", "nat" }, g[1]);
  Assert.Equal(new List<string> { "bat" }, g[2]);
  Assert.Equal(0, Words.GroupAnagrams(new string[0]).Count);
solution: |
  public static class Words
  {
      public static List<List<string>> GroupAnagrams(string[] words)
      {
          var groups = new Dictionary<string, List<string>>();
          var result = new List<List<string>>();
          foreach (var w in words)
          {
              var chars = w.ToCharArray();
              Array.Sort(chars);
              var key = new string(chars);
              if (!groups.TryGetValue(key, out var list))
              {
                  list = new List<string>();
                  groups[key] = list;
                  result.Add(list);
              }
              list.Add(w);
          }
          return result;
      }
  }
explain: |
  Ключ — отсортированные буквы. Список новой группы сразу добавляется в `result`, поэтому порядок групп совпадает с порядком первого появления: перебор словаря порядок не гарантирует. Сложность O(n · k log k), где k — длина слова.
variants:
  - prompt: |
      Допишите метод `FirstRepeated`: он возвращает первое число массива, которое встречается повторно (то, чей второй экземпляр стоит раньше всех). Если повторов нет — `null`. Решение за O(n).
    starter: |
      public static class Numbers
      {
          public static int? FirstRepeated(int[] a)
          {
          }
      }
    tests: |
      Assert.Equal(3, Numbers.FirstRepeated(new[] { 2, 3, 1, 3, 2 }));
      Assert.Equal(5, Numbers.FirstRepeated(new[] { 5, 5, 1, 1 }));
      Assert.Null(Numbers.FirstRepeated(new[] { 1, 2, 3 }));
      var big = Enumerable.Range(0, 100_000).Append(42).ToArray();
      Assert.Equal(42, Numbers.FirstRepeated(big));
    solution: |
      public static class Numbers
      {
          public static int? FirstRepeated(int[] a)
          {
              var seen = new HashSet<int>();
              foreach (var x in a)
              {
                  if (!seen.Add(x))
                      return x;
              }
              return null;
          }
      }
    explain: |
      Первый `false` от `HashSet.Add` — это первый момент, когда число встретилось повторно. В `[2, 3, 1, 3, 2]` вторая тройка стоит раньше второй двойки.
```

::::

::::traps

- **Два вложенных цикла** — повод спросить себя, нельзя ли запоминать просмотренное в `HashSet` или `Dictionary`.
- **Сначала проверка, потом добавление** — иначе элемент найдёт пару в самом себе.
- **`GetValueOrDefault(key) + 1`** — короткий счётчик без `ContainsKey`.
- **Порядок перебора `Dictionary` не гарантирован.** Нужен порядок первого появления — ведите отдельный список.
- **Ключ группы** одинаков внутри группы и различен между группами. Составной ключ — кортеж или `record`.
- **Не меняйте объект-ключ** после добавления в словарь.
- **Хеш-таблица стоит O(n) памяти** — называйте это вместе со скоростью.

::::

::::summary

```quiz
id: hashing-recall
type: recall
prompt: Какие приёмы с хеш-таблицами используют в задачах?
answer: |
  **Запомни, что видел:** `HashSet`/`Dictionary` превращают O(n²) перебор пар в O(n) проход. Две суммы: для `a[i]` ищем `target − a[i]` среди просмотренных (число → индекс), сначала проверка, потом добавление. Повторы — `HashSet.Add` возвращает `false`.
  **Set или Dictionary:** только «было ли» — set; нужно помнить индекс, количество, список — словарь.
  **Счётчик:** `freq[x] = freq.GetValueOrDefault(x) + 1`; LINQ `GroupBy` / `CountBy`; самый частый — `MaxBy`.
  **Группировка:** ключ одинаков внутри группы (анаграммы — отсортированные буквы, регистр — `ToLowerInvariant` или `OrdinalIgnoreCase`, составной — кортеж/record); «найти список или создать».
  **Ограничения:** O(n) памяти; порядок `Dictionary` не гарантирован; изменяемый ключ теряется.
  **Middle:** подмассивы с суммой k — префиксная сумма + словарь частот префиксов с `[0] = 1`; `IEqualityComparer<T>` для своих правил равенства.
```

::::

::::test

```quiz
id: test-why-hash
type: choice
part: "Приём «запомни, что видел»"
prompt: Почему хеш-таблица ускоряет задачи вида «найти пару элементов»?
options:
  - "Проверка «встречалось ли значение» стоит O(1), и вложенный цикл заменяется одним проходом"
  - "Хеш-таблица сортирует элементы"
  - "Хеш-таблица занимает меньше памяти, чем массив"
  - "Она выполняет поиск параллельно"
answer: 0
explain: |
  Вместо внутреннего цикла поиска — один запрос к таблице. Время O(n), но память O(n).
```

```quiz
id: test-set-or-dict
type: choice
part: "Приём «запомни, что видел»"
prompt: В задаче «две суммы» нужно вернуть индексы найденных элементов. Какую коллекцию использовать для просмотренных чисел?
options:
  - "Dictionary<int, int>: число → индекс"
  - "HashSet<int>"
  - "List<int>"
  - "Queue<int>"
answer: 0
explain: |
  `HashSet` ответит только «было ли число», но не скажет его индекс. В словаре значение — индекс.
```

```quiz
id: test-check-first
type: output
part: "Приём «запомни, что видел»"
prompt: Что выведет код, где добавление стоит до проверки?
code: |
  var a = new[] { 2, 5 };
  var seen = new HashSet<int>();
  foreach (var x in a)
  {
      seen.Add(x);
      if (seen.Contains(4 - x))
      {
          Console.WriteLine($"{x} + {4 - x}");
          break;
      }
  }
answer: "2 + 2"
explain: |
  Двойка сначала добавлена, потом нашла саму себя как пару, хотя второй двойки в массиве нет. Проверять нужно до добавления.
```

```quiz
id: test-dup-cost
type: choice
part: "Приём «запомни, что видел»"
prompt: Какая сложность у поиска повторов с помощью HashSet?
options:
  - "O(n) по времени и O(n) по памяти"
  - "O(n²) по времени и O(1) по памяти"
  - "O(n log n) по времени и O(1) по памяти"
  - "O(1) по времени"
answer: 0
explain: |
  Один проход, каждая операция с набором — O(1). В наборе может оказаться до n элементов.
```

```quiz
id: test-counter
type: output
part: "Подсчёт и группировка"
prompt: Что выведет код?
code: |
  var freq = new Dictionary<int, int>();
  foreach (var x in new[] { 1, 2, 1, 3, 1 })
      freq[x] = freq.GetValueOrDefault(x) + 1;
  Console.WriteLine($"{freq[1]} {freq.GetValueOrDefault(9)}");
answer: "3 0"
explain: |
  Единица встречается трижды. Для отсутствующего ключа 9 `GetValueOrDefault` возвращает 0, исключения нет.
variants:
  - code: |
      var freq = new Dictionary<char, int>();
      foreach (var c in "abca")
          freq[c] = freq.GetValueOrDefault(c) + 1;
      Console.WriteLine($"{freq['a']} {freq.Count}");
    answer: "2 3"
    explain: |
      a встречается дважды, различных символов три: a, b, c.
```

```quiz
id: test-indexer-missing
type: choice
part: "Подсчёт и группировка"
prompt: "Почему счётчик `freq[w]++` бросает исключение для нового слова?"
options:
  - "Чтение freq[w] по отсутствующему ключу бросает KeyNotFoundException"
  - "Оператор ++ не работает со словарями"
  - "Словарь не может хранить int"
  - "Строки нельзя использовать как ключи"
answer: 0
explain: |
  `++` сначала читает значение. Для нового ключа нужно `freq[w] = freq.GetValueOrDefault(w) + 1` или `TryGetValue`.
```

```quiz
id: test-anagram-key
type: output
part: "Подсчёт и группировка"
prompt: Что выведет код?
code: |
  static string Key(string w)
  {
      var c = w.ToCharArray();
      Array.Sort(c);
      return new string(c);
  }
  Console.WriteLine($"{Key("listen")} {Key("silent") == Key("listen")}");
answer: "eilnst True"
explain: |
  Буквы сортируются по алфавиту. У анаграмм получается одна и та же строка-ключ.
```

```quiz
id: test-composite
type: choice
part: "Подсчёт и группировка"
prompt: Как удобнее всего сделать ключ словаря из двух чисел x и y?
options:
  - "Кортеж (x, y) или record: у них уже есть Equals и GetHashCode по значениям"
  - "Строку x + y без разделителя"
  - "Сумму x + y"
  - "Обычный класс без переопределения Equals"
answer: 0
explain: |
  Сумма и склейка без разделителя дают совпадения у разных пар: 1 + 23 и 12 + 3. Класс без `Equals` сравнивается по ссылке.
```

```quiz
id: test-order
type: choice
part: "Подсчёт и группировка"
prompt: Нужно вывести группы в порядке первого появления. Почему не стоит полагаться на перебор Dictionary?
options:
  - "Порядок перебора Dictionary не гарантирован документацией и может меняться после удалений"
  - "Dictionary всегда перебирает ключи по алфавиту"
  - "Dictionary нельзя перебирать через foreach"
  - "Dictionary перебирает элементы в обратном порядке"
answer: 0
explain: |
  Надёжно — вести отдельный список групп и добавлять в него при первой встрече ключа.
```

```quiz
id: test-group-bug
type: find-bug
part: "Подсчёт и группировка"
prompt: Код должен сгруппировать слова по длине, но бросает исключение. В какой строке ошибка?
code: |
  var groups = new Dictionary<int, List<string>>();
  foreach (var w in new[] { "a", "bb", "c" })
  {
      groups[w.Length].Add(w);
  }
answer: 4
explain: |
  Для новой длины списка в словаре ещё нет, и чтение `groups[w.Length]` бросает `KeyNotFoundException`. Нужно «найти или создать» через `TryGetValue`.
```

```quiz
id: test-subarray
type: output
part: "Подсчёт и группировка"
level: middle
prompt: Что выведет код?
code: |
  var a = new[] { 1, 1, 1 };
  int k = 2, count = 0;
  long prefix = 0;
  var seen = new Dictionary<long, int> { [0] = 1 };
  foreach (var x in a)
  {
      prefix += x;
      count += seen.GetValueOrDefault(prefix - k);
      seen[prefix] = seen.GetValueOrDefault(prefix) + 1;
  }
  Console.WriteLine(count);
answer: "2"
explain: |
  Подмассивы с суммой 2: элементы [0..1] и [1..2]. Префиксы 1, 2, 3; для 2 нашлась сумма 0, для 3 — сумма 1.
```

```quiz
id: test-comparer
type: choice
part: "Подсчёт и группировка"
level: middle
prompt: Как сделать словарь со строковыми ключами без учёта регистра?
options:
  - "new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)"
  - "new Dictionary<string, int>(ignoreCase: true)"
  - "Переопределить ToString у string"
  - "Это невозможно"
answer: 0
explain: |
  Компаратор задаёт, как словарь считает хеш и сравнивает ключи. «Key» и «KEY» становятся одним ключом.
```

::::
