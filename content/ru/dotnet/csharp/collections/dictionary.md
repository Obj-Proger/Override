---
id: csharp.collections.dictionary
title: Dictionary и хеш-таблица
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 4
requires: [csharp.collections.list, csharp.oop.equality]
quickCheck: [dict-add-duplicate, dict-indexer-set, dict-missing-key, mutable-key]
testMinutes: 6
---

::::warmup

```quiz
id: dict-indexer-set
type: output
prompt: Что выведет код?
code: |
  var stock = new Dictionary<string, int>();
  stock["чай"] = 5;
  stock["чай"] = 8;
  Console.WriteLine($"{stock.Count} {stock["чай"]}");
answer: "1 8"
explain: |
  Присваивание через индексатор добавляет ключ, если его нет, и **заменяет** значение, если ключ уже есть. Ключи в словаре уникальны.
variants:
  - code: |
      var stock = new Dictionary<string, int>();
      stock["чай"] = 5;
      stock["кофе"] = 3;
      stock["чай"] += 2;
      Console.WriteLine($"{stock.Count} {stock["чай"]}");
    answer: "2 7"
    explain: |
      Два разных ключа — два элемента. `stock["чай"] += 2` читает значение 5, прибавляет 2 и записывает 7.
```

::::

::::part Основные операции

Часто нужно найти что-то не по номеру, а по названию: цену по названию товара, пользователя по логину, количество по слову. В списке пришлось бы перебирать все элементы подряд. Для такого поиска есть **`Dictionary<TKey, TValue>`** — словарь.

Словарь хранит пары «ключ — значение» и быстро находит значение по ключу, как бумажный словарь находит перевод по слову. `TKey` — тип ключа, `TValue` — тип значения. Ключи в словаре не повторяются.

```csharp
var prices = new Dictionary<string, decimal>
{
    ["чай"] = 120,
    ["кофе"] = 200
};

prices.Add("сок", 90);  // добавить; если ключ уже есть — исключение
prices["вода"] = 50;    // добавить или заменить — без исключения
prices.Remove("сок");   // удалить; вернёт false, если ключа нет

Console.WriteLine(prices["кофе"]);               // 200
Console.WriteLine(prices.ContainsKey("какао"));  // False
Console.WriteLine(prices.Count);                 // 3
```

**Чтение отсутствующего ключа** через индексатор бросает `KeyNotFoundException`. Если ключа может не быть, используют **`TryGetValue`** — он возвращает `bool` и кладёт значение в `out`-переменную:

```csharp
if (prices.TryGetValue("какао", out decimal price))
    Console.WriteLine(price);
else
    Console.WriteLine("Нет в меню");

decimal tea = prices.GetValueOrDefault("чай");     // 120
decimal none = prices.GetValueOrDefault("какао");  // 0: значение по умолчанию для decimal
```

`ContainsKey` + индексатор — это два поиска, а `TryGetValue` — один, поэтому для «проверить и прочитать» берут его.

**Перебор** даёт пары `KeyValuePair<TKey, TValue>`, их удобно деконструировать:

```csharp
foreach (var (item, cost) in prices)
    Console.WriteLine($"{item}: {cost}");

foreach (string key in prices.Keys) { }       // только ключи
foreach (decimal value in prices.Values) { }  // только значения
```

Порядок перебора словаря **не гарантирован**. Пока элементы только добавляются, он обычно совпадает с порядком добавления, но после удалений это уже не так, и полагаться на него нельзя. Нужен порядок по ключу — `SortedDictionary`.

```quiz
id: dict-add-duplicate
type: choice
prompt: Что произойдёт при выполнении кода?
code: |
  var users = new Dictionary<int, string>();
  users.Add(1, "Анна");
  users.Add(1, "Борис");
options:
  - "Исключение ArgumentException: ключ уже есть"
  - "Значение заменится на «Борис»"
  - "В словаре окажутся два элемента с ключом 1"
  - "Второй вызов молча ничего не сделает"
answer: 0
explain: |
  `Add` требует новый ключ и бросает исключение, если такой уже есть. Заменить значение можно индексатором: `users[1] = "Борис"`.
variants:
  - code: |
      var users = new Dictionary<int, string>();
      users.Add(1, "Анна");
      users[1] = "Борис";
    options:
      - "Значение заменится на «Борис»"
      - "Исключение ArgumentException: ключ уже есть"
      - "В словаре окажутся два элемента с ключом 1"
      - "Второе присваивание молча ничего не сделает"
    explain: |
      Индексатор при записи добавляет ключ или заменяет значение существующего — без исключения.
```

```quiz
id: dict-missing-key
type: choice
prompt: Что произойдёт при выполнении кода?
code: |
  var ages = new Dictionary<string, int> { ["Анна"] = 30 };
  int age = ages["Борис"];
  Console.WriteLine(age);
options:
  - "Исключение KeyNotFoundException"
  - "Выведет 0"
  - "Ошибка компиляции"
  - "Выведет null"
answer: 0
explain: |
  Чтение через индексатор отсутствующего ключа бросает исключение. Без исключения — `TryGetValue` или `GetValueOrDefault`.
variants:
  - code: |
      var ages = new Dictionary<string, int> { ["Анна"] = 30 };
      int age = ages.GetValueOrDefault("Борис");
      Console.WriteLine(age);
    options:
      - "Выведет 0"
      - "Исключение KeyNotFoundException"
      - "Ошибка компиляции"
      - "Выведет null"
    explain: |
      `GetValueOrDefault` для отсутствующего ключа возвращает значение по умолчанию типа — для `int` это 0.
```

::::

::::part Как устроена хеш-таблица

Словарь находит значение по ключу за **O(1)** в среднем, то есть не перебирая элементы: время поиска не растёт с размером словаря. Как это возможно?

Представь гардероб с пронумерованными крючками. Чтобы не искать пальто по всему залу, номер крючка вычисляют из самого пальто: например, по первой букве фамилии владельца. Тогда искать нужно только на одном крючке. Словарь устроен так же и называется **хеш-таблицей**:

1. У ключа вызывается `GetHashCode()` — получается число.
2. По числу вычисляется номер **корзины**: остаток от деления хеша на количество корзин.
3. В корзине лежат только записи с таким номером — обычно одна-две. Словарь проходит по ним и сравнивает ключи через `Equals`.

Хеш-код из шага 1 — это то число, которое возвращает `GetHashCode` из темы про равенство. Корзины — это «крючки гардероба».

![Устройство хеш-таблицы](hash-table.svg "Хеш выбирает корзину, а Equals ищет нужный ключ только среди её записей")

Если у двух ключей совпал номер корзины — это **коллизия**: они лежат в одной цепочке, и поиск сравнивает их по очереди. Пока цепочки короткие, поиск, добавление и удаление занимают O(1).

Когда записей становится столько же, сколько корзин, словарь **расширяется**: создаёт примерно вдвое больше корзин и раскладывает все записи заново. Как и у `List`, ёмкость можно задать заранее: `new Dictionary<string, int>(10_000)`.

| | `List<T>` | `Dictionary<TKey, TValue>` |
|---|---|---|
| Поиск значения | O(n) перебором | O(1) по ключу |
| Доступ | по индексу | по ключу |
| Порядок | сохраняется | не гарантирован |
| Память | только элементы | ещё корзины, хеши и ссылки на следующую запись |

Отсюда типичный приём: в задачах «найти, есть ли в массиве повторы» или «посчитать частоту слов» — словарь (или множество) превращает O(n²) двойной цикл в один проход O(n).

```quiz
id: dict-complexity
type: choice
prompt: Почему поиск по ключу в Dictionary в среднем не зависит от количества элементов?
options:
  - "Хеш ключа сразу указывает корзину, и сравнивать нужно только несколько записей в ней"
  - "Словарь хранит ключи отсортированными и ищет делением пополам"
  - "Словарь перебирает элементы, но делает это параллельно"
  - "Ключи хранятся по индексу, равному самому ключу"
answer: 0
explain: |
  Хеш-код переводится в номер корзины, а `Equals` проверяет только записи этой корзины. При хорошем хешировании их одна-две.
```

::::

::::part Ключи: хеш и равенство

Словарь ищет по `GetHashCode` и `Equals` ключа. Поэтому от ключей требуется три вещи:

- **Правильное равенство.** Для `string`, чисел, `Guid`, `DateTime`, перечислений, записей и кортежей всё уже реализовано. Свой класс без переопределения сравнивается по ссылке: два объекта с одинаковыми полями — два разных ключа.
- **Неизменяемость.** Если поле ключа изменилось после добавления, изменился и хеш — словарь будет искать в другой корзине и ключ «потеряет».
- **Не `null`.** Ключ `null` бросает `ArgumentNullException`. Значения `null` можно.

```csharp
var key = new Tag { Name = "cs" };  // Tag сравнивается по Name
var tags = new Dictionary<Tag, int> { [key] = 1 };

key.Name = "net";                          // поменяли поле ключа
Console.WriteLine(tags.ContainsKey(key));  // False: хеш другой, ищем не в той корзине
Console.WriteLine(tags.Count);             // 1: запись осталась, но её не найти

class Tag
{
    public string Name { get; set; } = "";
    public override bool Equals(object? obj) => obj is Tag t && t.Name == Name;
    public override int GetHashCode() => Name.GetHashCode();
}
```

**Свой способ сравнения** передают в конструктор — например, чтобы ключи-строки не различались по регистру:

```csharp
var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
headers["Content-Type"] = "text/html";
Console.WriteLine(headers["content-type"]);  // text/html
```

```quiz
id: mutable-key
type: output
prompt: Что выведет код?
code: |
  var point = new Point { X = 1 };
  var map = new Dictionary<Point, string> { [point] = "старт" };
  point.X = 2;
  Console.WriteLine(map.ContainsKey(point));

  class Point
  {
      public int X { get; set; }
      public override bool Equals(object? obj) => obj is Point p && p.X == X;
      public override int GetHashCode() => X;
  }
answer: "False"
explain: |
  Запись лежит в корзине, вычисленной по хешу 1. После изменения хеш стал 2, и словарь ищет в другой корзине. Ключи должны быть неизменяемыми.
variants:
  - code: |
      var map = new Dictionary<Point, string> { [new Point { X = 1 }] = "старт" };
      Console.WriteLine(map.ContainsKey(new Point { X = 1 }));

      class Point
      {
          public int X { get; set; }
      }
    answer: "False"
    explain: |
      `Point` не переопределяет `Equals` и `GetHashCode`, поэтому ключи сравниваются по ссылке. Новый объект — другой ключ, хоть поля и совпадают.
  - code: |
      var map = new Dictionary<Point, string> { [new Point(1)] = "старт" };
      Console.WriteLine(map.ContainsKey(new Point(1)));

      record Point(int X);
    answer: "True"
    explain: |
      Запись сравнивается по значению и даёт одинаковый хеш для равных значений — новый объект с теми же данными находит ключ.
```

:::level middle

**Худший случай — O(n).** Если у многих ключей одинаковый хеш (плохой `GetHashCode`, например всегда `0`), все записи окажутся в одной корзине, и словарь превратится в медленный список. Этим пользуется атака hash flooding: злоумышленник специально присылает ключи с одинаковым хешем, и сервер начинает тормозить. Поэтому хеш строк в .NET **случайный для каждого запуска процесса** — `"abc".GetHashCode()` в разных запусках разный, и хеш нельзя сохранять в файлы и базы.

**Внутреннее устройство.** Словарь хранит два массива: `buckets` (номер первой записи цепочки для каждой корзины) и `entries` (записи: хеш, ключ, значение, номер следующей). Удалённые записи попадают в список свободных и переиспользуются — поэтому после удалений порядок перебора меняется. Количество корзин — простое число, чтобы остаток от деления распределял хеши равномернее.

**Без двойного поиска.** `CollectionsMarshal.GetValueRefOrAddDefault(dict, key, out bool exists)` возвращает ссылку на значение в словаре, создав запись при необходимости: счётчик увеличивается одним поиском вместо двух.

**Потоки.** `Dictionary` не потокобезопасен для записи. Для доступа из нескольких потоков есть `ConcurrentDictionary<TKey, TValue>`.

```quiz
id: string-hash-random
type: choice
level: middle
prompt: Почему нельзя сохранять результат string.GetHashCode() в базу данных, чтобы потом искать по нему?
options:
  - "Хеш строк в .NET меняется от запуска к запуску процесса"
  - "Хеш строк всегда равен нулю"
  - "GetHashCode для строк бросает исключение"
  - "Хеш строки слишком длинный для базы"
answer: 0
explain: |
  Случайный хеш защищает словари от подобранных ключей с одинаковым хешем. Для устойчивого хеша используют криптографические функции вроде SHA-256.
```

:::

::::

::::practice

```quiz
id: word-count-task
type: code
lang: csharp
prompt: |
  Допишите метод `CountWords`: он возвращает словарь, где ключ — слово, а значение — сколько раз оно встретилось в массиве. Регистр важен: «Кот» и «кот» — разные слова.
starter: |
  public static class TextStats
  {
      public static Dictionary<string, int> CountWords(string[] words)
      {
      }
  }
tests: |
  var counts = TextStats.CountWords(new[] { "кот", "пёс", "кот", "кот" });
  Assert.Equal(2, counts.Count);
  Assert.Equal(3, counts["кот"]);
  Assert.Equal(1, counts["пёс"]);
  Assert.Equal(0, TextStats.CountWords(new string[0]).Count);
solution: |
  public static class TextStats
  {
      public static Dictionary<string, int> CountWords(string[] words)
      {
          var counts = new Dictionary<string, int>();
          foreach (var word in words)
          {
              counts.TryGetValue(word, out int current);
              counts[word] = current + 1;
          }
          return counts;
      }
  }
explain: |
  Один проход по массиву, и каждый поиск в словаре — O(1). `TryGetValue` для нового слова оставляет `current` равным 0, поэтому отдельная проверка не нужна.
variants:
  - prompt: |
      Допишите метод `CountLetters`: он возвращает словарь, где ключ — символ строки, а значение — сколько раз он встретился. Пробелы не считаются.
    starter: |
      public static class TextStats
      {
          public static Dictionary<char, int> CountLetters(string text)
          {
          }
      }
    tests: |
      var counts = TextStats.CountLetters("мама мыла");
      Assert.Equal(4, counts.Count);
      Assert.Equal(3, counts['м']);
      Assert.Equal(3, counts['а']);
      Assert.False(counts.ContainsKey(' '));
      Assert.Equal(1, counts['ы']);
    solution: |
      public static class TextStats
      {
          public static Dictionary<char, int> CountLetters(string text)
          {
              var counts = new Dictionary<char, int>();
              foreach (char c in text)
              {
                  if (c == ' ')
                      continue;
                  counts[c] = counts.GetValueOrDefault(c) + 1;
              }
              return counts;
          }
      }
    explain: |
      `GetValueOrDefault` даёт 0 для символа, который встретился впервые. Каждый символ обрабатывается за O(1).
```

```quiz
id: first-duplicate-task
type: code
lang: csharp
prompt: |
  Допишите метод `FirstRepeatIndex`: он возвращает индекс первого элемента, значение которого уже встречалось раньше в массиве, или -1, если повторов нет. Решите за один проход, запоминая увиденные значения в словаре или множестве.
starter: |
  public static class Search
  {
      public static int FirstRepeatIndex(int[] numbers)
      {
      }
  }
tests: |
  Assert.Equal(3, Search.FirstRepeatIndex(new[] { 5, 1, 7, 1, 5 }));
  Assert.Equal(-1, Search.FirstRepeatIndex(new[] { 1, 2, 3 }));
  Assert.Equal(1, Search.FirstRepeatIndex(new[] { 4, 4 }));
  Assert.Equal(-1, Search.FirstRepeatIndex(new int[0]));
solution: |
  public static class Search
  {
      public static int FirstRepeatIndex(int[] numbers)
      {
          var seen = new Dictionary<int, bool>();
          for (int i = 0; i < numbers.Length; i++)
          {
              if (seen.ContainsKey(numbers[i]))
                  return i;
              seen[numbers[i]] = true;
          }
          return -1;
      }
  }
explain: |
  Двойной цикл проверял бы каждую пару — O(n²). Словарь отвечает «видели ли значение» за O(1), и весь массив проходится один раз. Для такой задачи ещё удобнее `HashSet<int>` — множество, которое хранит только ключи.
```

::::

::::traps

- **`Add` с существующим ключом бросает исключение**, индексатор при записи — заменяет значение.
- **Индексатор при чтении отсутствующего ключа бросает `KeyNotFoundException`.** Используйте `TryGetValue`.
- **Порядок перебора словаря не гарантирован.**
- **Ключ своего класса без `Equals` и `GetHashCode` сравнивается по ссылке.**
- **Изменяемый ключ теряется** после изменения полей, участвующих в хеше.
- **Ключ не может быть `null`.**

::::

::::summary

```quiz
id: dictionary-recall
type: recall
prompt: Как работать с Dictionary, как устроена хеш-таблица и какие требования предъявляются к ключам?
answer: |
  **Операции**: `Add` (исключение для существующего ключа), индексатор при записи — добавить или заменить, при чтении отсутствующего ключа — `KeyNotFoundException`; поэтому читают через `TryGetValue` или `GetValueOrDefault`. `ContainsKey`, `Remove`, перебор пар `KeyValuePair` с деконструкцией. Порядок перебора не гарантирован.
  **Устройство**: хеш ключа → номер корзины (остаток от деления) → цепочка записей, где ключ ищется через `Equals`. Совпадение корзин — коллизия. При заполнении корзин становится примерно вдвое больше, записи раскладываются заново. Поиск, добавление, удаление — O(1) в среднем, O(n) в худшем случае при плохом хеше.
  **Ключи**: правильные `Equals` и `GetHashCode` (свой класс без них сравнивается по ссылке), неизменяемые поля в хеше (иначе ключ теряется), не `null`. Своё сравнение — через `IEqualityComparer`, например `StringComparer.OrdinalIgnoreCase`.
```

::::

::::test

```quiz
id: test-dict-trygetvalue
type: output
part: "Основные операции"
prompt: Что выведет код?
code: |
  var menu = new Dictionary<string, int> { ["чай"] = 120 };
  if (menu.TryGetValue("кофе", out int price))
      Console.WriteLine(price);
  else
      Console.WriteLine($"нет, {price}");
answer: "нет, 0"
explain: |
  Ключа нет: `TryGetValue` вернул `false` и записал в `price` значение по умолчанию — 0.
```

```quiz
id: test-dict-remove
type: output
part: "Основные операции"
prompt: Что выведет код?
code: |
  var d = new Dictionary<int, string> { [1] = "a", [2] = "b" };
  bool first = d.Remove(1);
  bool second = d.Remove(1);
  Console.WriteLine($"{first} {second} {d.Count}");
answer: "True False 1"
explain: |
  Первое удаление нашло ключ, второе — уже нет и вернуло `false` без исключения.
```

```quiz
id: test-dict-two-lookups
type: choice
part: "Основные операции"
prompt: Почему для «проверить ключ и прочитать значение» лучше TryGetValue, чем ContainsKey и затем индексатор?
options:
  - "TryGetValue ищет ключ один раз, а ContainsKey плюс индексатор — два"
  - "ContainsKey не работает со строками"
  - "Индексатор всегда бросает исключение"
  - "TryGetValue сортирует словарь"
answer: 0
explain: |
  Результат одинаковый, но второй вариант дважды считает хеш и проходит по корзине.
```

```quiz
id: test-dict-order
type: choice
part: "Основные операции"
prompt: В каком порядке foreach перебирает элементы Dictionary?
options:
  - "Порядок не гарантирован, полагаться на него нельзя"
  - "Всегда в порядке добавления"
  - "Всегда отсортированными по ключу"
  - "Всегда отсортированными по значению"
answer: 0
explain: |
  Без удалений порядок часто совпадает с порядком добавления, но это деталь реализации. Для порядка по ключу есть `SortedDictionary`.
```

```quiz
id: test-hash-bucket
type: choice
part: "Как устроена хеш-таблица"
prompt: Как Dictionary находит корзину для ключа?
options:
  - "Берёт остаток от деления хеш-кода ключа на количество корзин"
  - "Перебирает все корзины по очереди"
  - "Сортирует ключи и делит пополам"
  - "Использует ключ как индекс массива"
answer: 0
explain: |
  Хеш-код переводится в номер корзины одной операцией, поэтому поиск не зависит от размера словаря.
```

```quiz
id: test-collision
type: choice
part: "Как устроена хеш-таблица"
prompt: Что такое коллизия в хеш-таблице?
options:
  - "Два разных ключа попали в одну корзину"
  - "Два одинаковых ключа добавлены в словарь"
  - "Словарь переполнился и упал"
  - "Ключ равен null"
answer: 0
explain: |
  Коллизии нормальны: записи одной корзины хранятся цепочкой и различаются через `Equals`.
```

```quiz
id: test-dict-vs-list
type: choice
part: "Как устроена хеш-таблица"
prompt: Нужно много раз проверять, есть ли пользователь с данным логином среди 100 000 пользователей. Что выбрать?
options:
  - "Dictionary с логином в качестве ключа"
  - "List пользователей и Contains"
  - "Массив пользователей и перебор"
  - "List, отсортированный по имени"
answer: 0
explain: |
  Поиск по ключу в словаре — O(1) в среднем, а перебор списка — O(n) на каждую проверку.
```

```quiz
id: test-dict-worst
type: choice
part: "Как устроена хеш-таблица"
prompt: |
  У ключей словаря метод `GetHashCode` всегда возвращает 0. Что будет с поиском?
options:
  - "Все записи попадут в одну корзину, и поиск станет перебором — O(n)"
  - "Ошибка компиляции"
  - "Словарь будет работать так же быстро"
  - "Все ключи станут равны"
answer: 0
explain: |
  Словарь останется правильным — `Equals` различит ключи, — но потеряет скорость.
```

```quiz
id: test-key-class-ref
type: output
part: "Ключи: хеш и равенство"
prompt: Что выведет код?
code: |
  var visits = new Dictionary<City, int>();
  visits[new City { Name = "Казань" }] = 1;
  visits[new City { Name = "Казань" }] = 2;
  Console.WriteLine(visits.Count);

  class City
  {
      public string Name { get; init; } = "";
  }
answer: "2"
explain: |
  `City` не переопределяет `Equals` и `GetHashCode`, и два объекта — два разных ключа. С `record City(string Name)` был бы один.
```

```quiz
id: test-key-null
type: choice
part: "Ключи: хеш и равенство"
prompt: Что произойдёт при `dict[null] = 5` для Dictionary<string, int>?
options:
  - "Исключение ArgumentNullException"
  - "Добавится элемент с ключом null"
  - "Ничего не произойдёт"
  - "Ключ превратится в пустую строку"
answer: 0
explain: |
  Ключ `null` словарь не принимает: у `null` нельзя вызвать `GetHashCode`. Значения `null` допустимы.
```

```quiz
id: test-ignore-case-dict
type: output
part: "Ключи: хеш и равенство"
prompt: Что выведет код?
code: |
  var roles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
  roles["Admin"] = "все права";
  roles["ADMIN"] = "только чтение";
  Console.WriteLine($"{roles.Count} {roles["admin"]}");
answer: "1 только чтение"
explain: |
  Сравнитель без учёта регистра считает «Admin» и «ADMIN» одним ключом, поэтому второе присваивание заменило значение.
```

```quiz
id: test-dict-threads
type: choice
part: "Ключи: хеш и равенство"
level: middle
prompt: Что использовать, если в словарь пишут из нескольких потоков одновременно?
options:
  - "ConcurrentDictionary<TKey, TValue>"
  - "Обычный Dictionary — он потокобезопасен"
  - "SortedDictionary"
  - "List<KeyValuePair<TKey, TValue>>"
answer: 0
explain: |
  Одновременная запись в обычный `Dictionary` может повредить его внутренние массивы.
```

::::
