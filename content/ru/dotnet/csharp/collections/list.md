---
id: csharp.collections.list
title: List<T> изнутри
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 3
requires: [csharp.generics.constraints]
quickCheck: [list-remove-first, list-capacity, foreach-modify, insert-cost]
testMinutes: 6
---

::::warmup

```quiz
id: list-remove-first
type: output
prompt: Что выведет код?
code: |
  var numbers = new List<int> { 1, 2, 3, 2, 1 };
  numbers.Remove(2);
  Console.WriteLine(string.Join(",", numbers));
answer: "1,3,2,1"
explain: |
  `Remove` удаляет **первое** вхождение значения, а не все. Элементы после него сдвигаются влево.
variants:
  - code: |
      var numbers = new List<int> { 5, 6, 7, 8 };
      numbers.RemoveAt(2);
      Console.WriteLine(string.Join(",", numbers));
    answer: "5,6,8"
    explain: |
      `RemoveAt` удаляет элемент по индексу. Индекс 2 — третий элемент, `7`.
  - code: |
      var numbers = new List<int> { 1, 2, 3 };
      bool removed = numbers.Remove(9);
      Console.WriteLine($"{removed} {numbers.Count}");
    answer: "False 3"
    explain: |
      Значения 9 в списке нет. `Remove` не бросает исключение, а возвращает `false`.
```

::::

::::part Основные операции

У массива размер задаётся при создании и больше не меняется. Но чаще заранее неизвестно, сколько будет элементов: товары в корзине, строки из файла, пользователи из базы. Для этого есть **`List<T>`** — список. Он похож на массив, но умеет расти и уменьшаться. Это самая часто используемая коллекция в C#.

```csharp
var names = new List<string> { "Анна", "Борис" };  // инициализатор коллекции
List<int> empty = [];                              // выражение коллекции (C# 12)
List<int> primes = [2, 3, 5, 7];

names.Add("Вера");        // в конец
names.Insert(0, "Глеб");  // по индексу: Глеб, Анна, Борис, Вера
names.Remove("Борис");    // первое вхождение; вернёт false, если не нашлось
names.RemoveAt(0);        // по индексу: Анна, Вера

Console.WriteLine(names[1]);                // Вера: доступ по индексу, как у массива
Console.WriteLine(names.Count);             // 2: количество элементов
Console.WriteLine(names.Contains("Анна"));  // True
Console.WriteLine(names.IndexOf("Вера"));   // 1; -1, если элемента нет

foreach (string name in names)
    Console.WriteLine(name);
```

Ещё полезное:

- `AddRange(other)` — добавить все элементы другой коллекции;
- `Clear()` — удалить всё;
- `Sort()` — отсортировать на месте (элементы должны уметь сравниваться, как `IComparable<T>`);
- `Reverse()` — развернуть на месте;
- `ToArray()` — скопировать в массив.

Обращение по индексу за пределами `Count` бросает `ArgumentOutOfRangeException` — даже если внутри места больше (об этом следующая часть).

```quiz
id: list-ops-output
type: output
prompt: Что выведет код?
code: |
  var list = new List<string> { "b", "c" };
  list.Insert(0, "a");
  list.Add("d");
  list.RemoveAt(1);
  Console.WriteLine(string.Join("", list));
answer: "acd"
explain: |
  После `Insert(0, "a")` — `a b c`, после `Add` — `a b c d`, `RemoveAt(1)` убирает `b`.
variants:
  - code: |
      var list = new List<int> { 3, 1, 2 };
      list.Sort();
      list.Add(0);
      Console.WriteLine(string.Join("", list));
    answer: "1230"
    explain: |
      `Sort` упорядочивает элементы на месте, а `Add` потом просто добавляет `0` в конец.
```

::::

::::part Как устроен List: массив и ёмкость

Внутри `List<T>` — **обычный массив** и счётчик элементов. Поэтому доступ по индексу такой же быстрый, как у массива.

У списка два размера:

- **`Count`** — сколько элементов в списке;
- **`Capacity`** — сколько помещается во внутренний массив без расширения.

Когда массив заполнен, а нужно добавить ещё, список создаёт **новый массив вдвое больше**, копирует туда старые элементы, а старый массив выбрасывает:

![Рост List при добавлении](list-growth.svg "При нехватке места List создаёт массив вдвое больше и копирует элементы")

```csharp
var list = new List<int>();
Console.WriteLine(list.Capacity);  // 0: пустой список массив не выделяет
list.Add(1);
Console.WriteLine(list.Capacity);  // 4: первый массив на 4 элемента
for (int i = 0; i < 4; i++) list.Add(i);
Console.WriteLine(list.Capacity);  // 8: на пятом элементе ёмкость удвоилась
```

Копирование случается редко — при 4, 8, 16, 32… элементах, — поэтому в среднем `Add` быстрый. Но если заранее известно, сколько будет элементов, ёмкость задают сразу: `new List<int>(10_000)`. Тогда список не будет многократно расширяться и копировать данные.

**Стоимость операций.** Скорость операций обычно описывают тем, как время растёт с числом элементов `n`: **O(1)** — не зависит от размера, **O(n)** — растёт пропорционально размеру.

| Операция | Стоимость | Почему |
|---|---|---|
| `list[i]`, `list[i] = x` | O(1) | прямой доступ к ячейке массива |
| `Add(x)` | O(1) в среднем | обычно есть место; изредка — копирование |
| `Insert(0, x)`, `RemoveAt(0)` | O(n) | все элементы после позиции сдвигаются |
| `RemoveAt(Count - 1)` | O(1) | сдвигать нечего |
| `Contains(x)`, `IndexOf(x)`, `Remove(x)` | O(n) | перебор элементов по одному |

Отсюда правило: вставка и удаление в начале большого списка дорогие, а поиск значения — перебор. Если часто нужно проверять «есть ли элемент», подходит `HashSet<T>`, а если искать по ключу — `Dictionary<TKey, TValue>` (следующие темы).

```quiz
id: list-capacity
type: output
prompt: |
  Что выведет код? Первый внутренний массив `List` — на 4 элемента, при нехватке места ёмкость удваивается.
code: |
  var list = new List<int>();
  for (int i = 0; i < 5; i++)
      list.Add(i);
  Console.WriteLine($"{list.Count} {list.Capacity}");
answer: "5 8"
explain: |
  Пятый элемент не поместился в массив на 4, и список создал массив на 8. `Count` — число элементов, `Capacity` — размер внутреннего массива.
variants:
  - code: |
      var list = new List<int>(100);
      list.Add(1);
      Console.WriteLine($"{list.Count} {list.Capacity}");
    answer: "1 100"
    explain: |
      Ёмкость задана в конструкторе: массив на 100 элементов выделен сразу, а элемент в списке один.
  - code: |
      var list = new List<int>();
      for (int i = 0; i < 9; i++)
          list.Add(i);
      Console.WriteLine($"{list.Count} {list.Capacity}");
    answer: "9 16"
    explain: |
      Ёмкость растёт 4 → 8 → 16. Девятый элемент не поместился в 8.
```

```quiz
id: insert-cost
type: choice
prompt: В списке миллион элементов. Какая операция самая медленная?
options:
  - "Insert(0, x) — вставка в начало"
  - "list[500_000] — чтение по индексу"
  - "Add(x) — добавление в конец, когда есть свободное место"
  - "RemoveAt(list.Count - 1) — удаление последнего"
answer: 0
explain: |
  Вставка в начало сдвигает все миллион элементов на одну позицию. Чтение по индексу, добавление в конец при наличии места и удаление последнего не зависят от размера.
variants:
  - prompt: В списке миллион элементов. Какая операция самая медленная?
    options:
      - "Contains(x) для значения, которого нет в списке"
      - "list[0] — чтение первого элемента"
      - "Add(x) — добавление в конец, когда есть свободное место"
      - "list.Count — количество элементов"
    explain: |
      `Contains` перебирает элементы по одному и, не найдя значения, проверит все миллион. Остальные операции не зависят от размера.
```

::::

::::part Изменение во время перебора

Менять список внутри `foreach` по этому же списку нельзя: следующий шаг перебора бросит `InvalidOperationException` («коллекция была изменена»).

Как список это замечает: он ведёт счётчик изменений и увеличивает его при каждом `Add` или `Remove`. `foreach` запоминает счётчик в начале и на каждом шаге проверяет, не изменился ли он.

```csharp
var numbers = new List<int> { 1, 2, 3, 4 };
foreach (int n in numbers)
    if (n % 2 == 0)
        numbers.Remove(n);  // InvalidOperationException на следующем шаге
```

Как удалять правильно:

**Обратный цикл `for`** — идти с конца к началу. Удаление сдвигает только элементы правее текущего, а их мы уже прошли:

```csharp
for (int i = numbers.Count - 1; i >= 0; i--)
    if (numbers[i] % 2 == 0)
        numbers.RemoveAt(i);
```

Прямой `for` с удалением пропускает элементы: после `RemoveAt(i)` следующий элемент встаёт на место `i`, а цикл уже идёт к `i + 1`.

**Собрать новый список** из нужных элементов — часто самый понятный вариант. Ещё короче — `numbers.RemoveAll(...)` или LINQ, о них в темах про делегаты и LINQ.

```quiz
id: foreach-modify
type: choice
prompt: Что произойдёт при выполнении кода?
code: |
  var items = new List<string> { "a", "b", "c" };
  foreach (var item in items)
      if (item == "b")
          items.Remove(item);
options:
  - "Исключение InvalidOperationException"
  - "Из списка удалится b, останутся a и c"
  - "Ошибка компиляции"
  - "Список станет пустым"
answer: 0
explain: |
  Список нельзя менять внутри `foreach` по нему же: после удаления следующий шаг перебора обнаружит изменение и бросит исключение.
```

```quiz
id: forward-for-skip
type: output
prompt: Что выведет код?
code: |
  var numbers = new List<int> { 2, 4, 5, 6 };
  for (int i = 0; i < numbers.Count; i++)
      if (numbers[i] % 2 == 0)
          numbers.RemoveAt(i);
  Console.WriteLine(string.Join(",", numbers));
answer: "4,5"
explain: |
  При `i = 0` удаляется `2`, и `4` встаёт на индекс 0 — но цикл переходит к `i = 1` и пропускает её. Затем `5` нечётное, а `6` на индексе 2 удаляется. Удалять нужно в обратном цикле.
```

:::level middle

**Перебор без выделения памяти.** `foreach` перебирает коллекцию с помощью вспомогательного объекта-перечислителя (подробно — в теме про `IEnumerable`). У `List<T>` перечислитель — структура, поэтому `foreach` по `List<T>` не создаёт объектов в куче. Но если тот же список лежит в переменной типа `IEnumerable<T>`, перечислитель упаковывается в кучу. Это небольшая цена, заметная только в коде, который выполняется очень часто. Новые версии JIT в части случаев умеют убрать эту упаковку, но рассчитывать на это не стоит.

**Большие списки.** Массив больше ~85 000 байт попадает в отдельную область памяти — кучу больших объектов (LOH). Сборщик мусора чистит её реже обычной кучи и по умолчанию не сдвигает объекты, поэтому в ней остаются дыры. Подробно — в теме про сборщик мусора. Список из миллиона `int` при росте создаёт массивы 4 → 8 → … → 1 048 576 элементов, и каждый большой — в LOH. Заданная заранее ёмкость убирает промежуточные массивы. `TrimExcess()` уменьшает ёмкость до `Count`, если список больше расти не будет.

**`CollectionsMarshal.AsSpan(list)`** даёт `Span<T>` — «окно» прямо во внутренний массив списка, без проверки счётчика изменений. Пока используется это окно, список нельзя менять: при расширении он заменит массив, и окно будет смотреть в старый.

```quiz
id: list-struct-enumerator
type: choice
level: middle
prompt: Почему foreach по переменной типа List<int> не выделяет память, а по той же коллекции в переменной IEnumerable<int> — выделяет?
options:
  - "List<T> возвращает перечислитель-структуру, а через интерфейс она упаковывается"
  - "IEnumerable копирует все элементы в новый массив"
  - "foreach по List<T> вообще не использует перечислитель"
  - "Через интерфейс элементы int упаковываются по одному"
answer: 0
explain: |
  Компилятор вызывает `GetEnumerator` по типу переменной. Для `List<T>` это структура `List<T>.Enumerator`, а `IEnumerable<T>.GetEnumerator()` возвращает интерфейс — значит, упакованную структуру.
```

:::

::::

::::practice

```quiz
id: remove-negatives-task
type: code
lang: csharp
prompt: |
  Допишите метод `RemoveNegatives`: он удаляет из списка все отрицательные числа **в том же списке** и возвращает, сколько элементов удалено. Порядок оставшихся сохраняется.
starter: |
  public static class ListTools
  {
      public static int RemoveNegatives(List<int> numbers)
      {
      }
  }
tests: |
  var list = new List<int> { -1, -2, 3, -4, 5 };
  Assert.Equal(3, ListTools.RemoveNegatives(list));
  Assert.Equal(new List<int> { 3, 5 }, list);
  var positive = new List<int> { 1, 2 };
  Assert.Equal(0, ListTools.RemoveNegatives(positive));
  Assert.Equal(new List<int> { 1, 2 }, positive);
solution: |
  public static class ListTools
  {
      public static int RemoveNegatives(List<int> numbers)
      {
          int removed = 0;
          for (int i = numbers.Count - 1; i >= 0; i--)
          {
              if (numbers[i] < 0)
              {
                  numbers.RemoveAt(i);
                  removed++;
              }
          }
          return removed;
      }
  }
explain: |
  Обратный цикл не пропускает элементы: удаление сдвигает только то, что правее, а это уже проверено. Подряд идущие `-1, -2` в прямом цикле дали бы ошибку.
variants:
  - prompt: |
      Допишите метод `RemoveEmpty`: он удаляет из списка все пустые строки (`""`) **в том же списке** и возвращает, сколько элементов удалено. Порядок оставшихся сохраняется.
    starter: |
      public static class ListTools
      {
          public static int RemoveEmpty(List<string> lines)
          {
          }
      }
    tests: |
      var lines = new List<string> { "", "", "a", "", "b" };
      Assert.Equal(3, ListTools.RemoveEmpty(lines));
      Assert.Equal(new List<string> { "a", "b" }, lines);
      var full = new List<string> { "x" };
      Assert.Equal(0, ListTools.RemoveEmpty(full));
    solution: |
      public static class ListTools
      {
          public static int RemoveEmpty(List<string> lines)
          {
              int removed = 0;
              for (int i = lines.Count - 1; i >= 0; i--)
              {
                  if (lines[i] == "")
                  {
                      lines.RemoveAt(i);
                      removed++;
                  }
              }
              return removed;
          }
      }
    explain: |
      Обратный цикл безопасен для удаления: подряд идущие пустые строки не пропускаются.
```

```quiz
id: merge-unique-task
type: code
lang: csharp
prompt: |
  Допишите метод `Merge`: он возвращает **новый** список, в котором сначала идут элементы `first`, затем элементы `second`, которых ещё нет в результате. Исходные списки не меняются. Задайте ёмкость результата заранее.
starter: |
  public static class ListTools
  {
      public static List<string> Merge(List<string> first, List<string> second)
      {
      }
  }
tests: |
  var a = new List<string> { "чай", "кофе" };
  var b = new List<string> { "кофе", "сок", "чай", "вода" };
  Assert.Equal(new List<string> { "чай", "кофе", "сок", "вода" }, ListTools.Merge(a, b));
  Assert.Equal(2, a.Count);
  Assert.Equal(4, b.Count);
  Assert.Equal(new List<string> { "x" }, ListTools.Merge(new List<string>(), new List<string> { "x", "x" }));
solution: |
  public static class ListTools
  {
      public static List<string> Merge(List<string> first, List<string> second)
      {
          var result = new List<string>(first.Count + second.Count);
          result.AddRange(first);
          foreach (var item in second)
              if (!result.Contains(item))
                  result.Add(item);
          return result;
      }
  }
explain: |
  Ёмкость `first.Count + second.Count` хватит на любой исход, и список не будет расширяться. `Contains` у списка — перебор: на больших данных для проверки уникальности лучше `HashSet<T>`.
```

::::

::::traps

- **`Remove(x)` удаляет только первое вхождение** и возвращает `false`, если элемента нет.
- **`Count` — число элементов, `Capacity` — размер внутреннего массива.** Индекс за `Count` — исключение, даже если место есть.
- **Менять список внутри `foreach` по нему нельзя** — `InvalidOperationException`.
- **Прямой `for` с удалением пропускает элементы.** Удаляют в обратном цикле.
- **`Insert(0, …)`, `RemoveAt(0)`, `Contains` — O(n)** на большом списке.

::::

::::summary

```quiz
id: list-recall
type: recall
prompt: Как устроен List<T>, чем Count отличается от Capacity, какова стоимость основных операций и как правильно удалять элементы при переборе?
answer: |
  Внутри `List<T>` — массив и счётчик. **`Count`** — число элементов, **`Capacity`** — размер массива. Пустой список массив не выделяет, первый массив — на 4, при нехватке места создаётся массив вдвое больше, элементы копируются. Если размер известен, ёмкость задают в конструкторе.
  **Стоимость**: индекс — O(1), `Add` — O(1) в среднем, `Insert`/`RemoveAt` в начале — O(n) из-за сдвига, `Contains`/`IndexOf`/`Remove(x)` — O(n) перебором. Для частых проверок наличия — `HashSet<T>`, для поиска по ключу — `Dictionary`.
  **Удаление при переборе**: внутри `foreach` нельзя — `InvalidOperationException`. Удаляют обратным циклом `for` (прямой пропускает элементы) или собирают новый список. `Remove(x)` удаляет только первое вхождение.
```

::::

::::test

```quiz
id: test-list-indexof
type: output
part: "Основные операции"
prompt: Что выведет код?
code: |
  var colors = new List<string> { "red", "green", "blue" };
  Console.WriteLine(colors.IndexOf("blue") + colors.IndexOf("pink"));
answer: "1"
explain: |
  `IndexOf("blue")` — 2, а для отсутствующего элемента `IndexOf` возвращает -1. Сумма — 1.
```

```quiz
id: test-list-index-out
type: choice
part: "Основные операции"
prompt: Что произойдёт при выполнении кода?
code: |
  var list = new List<int>(10);
  list.Add(1);
  Console.WriteLine(list[5]);
options:
  - "Исключение ArgumentOutOfRangeException"
  - "Выведет 0"
  - "Ошибка компиляции"
  - "Выведет 1"
answer: 0
explain: |
  Ёмкость 10, но элемент один: `Count` равен 1. Индекс проверяется по `Count`, а не по размеру внутреннего массива.
```

```quiz
id: test-list-addrange
type: output
part: "Основные операции"
prompt: Что выведет код?
code: |
  var all = new List<int> { 1 };
  all.AddRange(new[] { 2, 3 });
  all.Insert(1, 9);
  Console.WriteLine(string.Join(" ", all));
answer: "1 9 2 3"
explain: |
  `AddRange` добавляет элементы в конец, `Insert(1, 9)` вставляет 9 на позицию 1 и сдвигает остальные.
```

```quiz
id: test-list-contains-sort
type: output
part: "Основные операции"
prompt: Что выведет код?
code: |
  var words = new List<string> { "дом", "кот", "арбуз" };
  words.Sort();
  Console.WriteLine($"{words[0]} {words.Contains("Кот")}");
answer: "арбуз False"
explain: |
  `Sort` упорядочивает строки по алфавиту, первым становится «арбуз». `Contains` сравнивает строки с учётом регистра, поэтому «Кот» не найден.
```

```quiz
id: test-list-inside
type: choice
part: "Как устроен List: массив и ёмкость"
prompt: Что хранит List<T> внутри?
options:
  - "Массив и количество занятых в нём элементов"
  - "Цепочку узлов, каждый со ссылкой на следующий"
  - "Хеш-таблицу"
  - "Дерево"
answer: 0
explain: |
  Поэтому доступ по индексу такой же быстрый, как у массива, а вставка в середину требует сдвига.
```

```quiz
id: test-list-growth-why-capacity
type: choice
part: "Как устроен List: массив и ёмкость"
prompt: Зачем передавать ёмкость в конструктор, например new List<User>(5000)?
options:
  - "Чтобы список не расширялся много раз и не копировал элементы при добавлении"
  - "Чтобы в список нельзя было добавить больше 5000 элементов"
  - "Чтобы список сразу содержал 5000 элементов"
  - "Чтобы элементы хранились без упаковки"
answer: 0
explain: |
  Ёмкость — размер внутреннего массива, а не ограничение и не количество элементов. Список всё равно может вырасти больше.
```

```quiz
id: test-list-removeat-end
type: choice
part: "Как устроен List: массив и ёмкость"
prompt: Почему удаление последнего элемента списка быстрое, а первого — медленное?
options:
  - "При удалении первого все остальные элементы сдвигаются влево, а после последнего сдвигать нечего"
  - "Первый элемент защищён и требует проверки"
  - "Последний элемент хранится отдельно от массива"
  - "Скорость удаления не зависит от позиции"
answer: 0
explain: |
  Список хранит элементы в массиве подряд, без пропусков, поэтому после удаления в начале хвост переносится.
```

```quiz
id: test-list-capacity-after
type: output
part: "Как устроен List: массив и ёмкость"
prompt: |
  Что выведет код? Первый внутренний массив `List` — на 4 элемента, при нехватке места ёмкость удваивается.
code: |
  var list = new List<char>();
  foreach (char c in "привет")
      list.Add(c);
  Console.WriteLine(list.Capacity - list.Count);
answer: "2"
explain: |
  Шесть символов: ёмкость выросла с 4 до 8, занято 6, свободно 2.
```

```quiz
id: test-foreach-remove
type: choice
part: "Изменение во время перебора"
prompt: Почему нельзя удалять элементы из List внутри foreach по этому же списку?
options:
  - "Перебор замечает изменение списка и бросает InvalidOperationException"
  - "Компилятор запрещает вызывать Remove внутри foreach"
  - "Удалённый элемент вернётся обратно"
  - "Это можно делать, ничего не случится"
answer: 0
explain: |
  Список хранит счётчик изменений, и перечислитель проверяет его на каждом шаге.
```

```quiz
id: test-reverse-for
type: output
part: "Изменение во время перебора"
prompt: Что выведет код?
code: |
  var numbers = new List<int> { 1, 2, 2, 3, 2 };
  for (int i = numbers.Count - 1; i >= 0; i--)
      if (numbers[i] == 2)
          numbers.RemoveAt(i);
  Console.WriteLine(string.Join(",", numbers));
answer: "1,3"
explain: |
  Обратный цикл удаляет все двойки: сдвигаются только элементы правее, а они уже проверены.
```

```quiz
id: test-forward-for-bug
type: choice
part: "Изменение во время перебора"
prompt: Что не так с удалением элементов в прямом цикле for (i от 0 до Count)?
options:
  - "После RemoveAt(i) следующий элемент встаёт на индекс i, а цикл переходит к i + 1 и пропускает его"
  - "Бросается InvalidOperationException"
  - "Цикл никогда не заканчивается"
  - "Удаляются лишние элементы"
answer: 0
explain: |
  Исключения нет — ошибка тихая: подряд идущие подходящие элементы удаляются через один.
```

```quiz
id: test-list-loh
type: choice
part: "Изменение во время перебора"
level: middle
prompt: Чем полезна заданная заранее ёмкость для списка из миллиона элементов, кроме скорости добавления?
options:
  - "Не создаются промежуточные большие массивы, которые попадают в кучу больших объектов"
  - "Список начинает хранить элементы на стеке"
  - "Элементы не попадают под сборку мусора"
  - "Список становится неизменяемым"
answer: 0
explain: |
  При росте список многократно выделяет массивы всё больше; крупные из них идут в LOH, которая собирается реже и по умолчанию не уплотняется.
```

::::
