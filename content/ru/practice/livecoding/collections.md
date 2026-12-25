---
id: practice.livecoding.collections
title: Задачи на коллекции и LINQ
level: junior
tracks: [backend, fullstack]
minutes: 50
order: 3
requires: [practice.livecoding.strings]
quickCheck: [pick-collection, any-vs-count, multiple-enum, tie-order]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-report
type: choice
prompt: "Задача: «по списку заказов вернуть трёх клиентов с наибольшей выручкой». Какой вопрос интервьюеру важнее всего задать до кода?"
options:
  - "Что делать, если у нескольких клиентов одинаковая выручка, и какой порядок нужен в результате"
  - "Сколько стоит лицензия Visual Studio"
  - "Можно ли не использовать LINQ"
  - "Какой формат даты в системе"
answer: 0
explain: |
  Без правила для равных значений результат зависит от порядка во входе, и тест «то проходит, то нет». Это частая деталь в задачах на отчёты.
```

::::

::::part Выбор коллекции

### Сначала операции, потом коллекция

Коллекцию выбирают по тому, **какие операции** нужны чаще всего. На собеседовании это стоит проговорить: «Мне нужно часто проверять, был ли элемент, — беру `HashSet`».

| Нужно | Коллекция | Стоимость |
|---|---|---|
| Порядок и доступ по индексу | `List<T>`, массив | индекс O(1), поиск O(n), вставка в середину O(n) |
| «Есть ли элемент» | `HashSet<T>` | O(1) в среднем |
| Значение по ключу, счётчики | `Dictionary<K, V>` | O(1) в среднем |
| Много значений на ключ | `Dictionary<K, List<V>>`, `ToLookup` | O(1) до списка |
| Обработка по порядку прихода | `Queue<T>` | O(1) с обоих концов |
| «Последнее добавленное» | `Stack<T>` | O(1) |
| Всегда отсортировано | `SortedDictionary`, `SortedSet` | O(log n) |
| Минимум/максимум с удалением | `PriorityQueue<T, P>` | O(log n) |
| Вставка/удаление в середине по ссылке | `LinkedList<T>` | O(1) по узлу |

### Комбинации

Часто одной коллекции мало. Типичные пары:

- `Dictionary` + `List` — быстрый поиск по ключу и сохранённый порядок;
- `Dictionary` + `LinkedList` — кэш LRU: поиск по ключу и перемещение в начало за O(1);
- `Queue` + счётчик — скользящее окно по времени;
- `Dictionary<K, int>` — частоты, «встречалось ли и сколько раз».

### Ключи словаря

Ключ должен быть **неизменяемым** и корректно реализовывать равенство. Для составных ключей удобны кортежи и записи: `Dictionary<(string City, int Year), decimal>` или `record Key(string City, int Year)` — у них равенство по значению уже есть. Изменяемый класс без переопределённого `Equals` как ключ — классическая ошибка: два «одинаковых» объекта дадут два разных ключа.

```quiz
id: pick-collection
type: choice
prompt: "Нужно хранить заказы и быстро находить заказ по номеру, а ещё выводить их в порядке добавления. Что выбрать?"
options:
  - "Dictionary<номер, Order> для поиска и List<Order> для порядка (или только List, если поиск редкий)"
  - "Только Stack<Order>"
  - "Только HashSet<Order>"
  - "SortedSet<Order> по сумме"
answer: 0
explain: |
  Комбинация двух структур — нормальное решение; о цене (двойная память, синхронизация при удалении) стоит сказать вслух.
variants:
  - prompt: "Нужно обрабатывать задачи по возрастанию приоритета и постоянно добавлять новые. Что выбрать?"
    options:
      - "PriorityQueue<Job, int>: добавление и извлечение минимума за O(log n)"
      - "List и сортировка после каждого добавления"
      - "Stack<Job>"
      - "HashSet<Job>"
    explain: |
      Пересортировка списка на каждое добавление — O(n log n) на операцию.
```

```quiz
id: composite-key
type: choice
prompt: "Нужно считать выручку по паре (город, год). Какой ключ словаря удобнее всего?"
options:
  - "Кортеж (string City, int Year) или запись — равенство по значению уже реализовано"
  - "Строка city + year без разделителя"
  - "Изменяемый класс без переопределения Equals"
  - "Два отдельных словаря"
answer: 0
explain: |
  Склейка строк без разделителя путает `("A1", 2020)` и `("A", 12020)`. Класс без `Equals` сравнивается по ссылке.
```

```quiz
id: queue-window
type: choice
prompt: "Нужно знать, сколько запросов пришло за последние 60 секунд, и запросы приходят по времени по возрастанию. Какая структура подходит?"
options:
  - "Queue времён запросов: новые добавляются в конец, устаревшие снимаются с начала"
  - "Stack"
  - "SortedSet с полным перебором"
  - "Dictionary<секунда, bool>"
answer: 0
explain: |
  Время только растёт, поэтому старые записи всегда в начале очереди. Каждая запись добавляется и снимается один раз.
```

::::

::::part LINQ без ловушек

### Отложенное выполнение

Запрос LINQ (`Where`, `Select`, `OrderBy`) — это **описание**, оно выполняется при перечислении. Значит:

- каждое перечисление выполняет запрос **заново** (и заново вызывает лямбды, базу или файл);
- изменения исходной коллекции до перечисления видны в результате;
- исключение из лямбды вылетает не там, где запрос написан, а там, где его перебирают.

Если результат нужен несколько раз — материализуйте один раз: `ToList()`, `ToArray()`, `ToDictionary()`.

### Any, Count, First, Single

| Нужно | Пишите | Почему |
|---|---|---|
| Есть ли хоть один | `Any()` / `Any(x => …)` | останавливается на первом |
| Сколько | `Count` у списка, `Count()` у последовательности | `Count()` перебирает всё |
| Первый подходящий, обязательно есть | `First(…)` | исключение, если нет |
| Первый или ничего | `FirstOrDefault(…)` | `null`/`default`, если нет |
| Ровно один | `Single(…)` | исключение, если 0 или больше одного |

`Count() > 0` вместо `Any()` — лишний полный проход. `Single` для поиска по уникальному ключу — бесплатная проверка инварианта.

### Порядок и равные значения

`OrderBy` в LINQ **устойчивый**: равные элементы сохраняют исходный порядок. Но полагаться на исходный порядок в задачах опасно — лучше явно добавить второй ключ: `OrderByDescending(x => x.Total).ThenBy(x => x.Name)`. Так результат определён при любых входных данных.

### Группировка

`GroupBy` возвращает группы с `Key` и элементами. Частые шаги отчёта: сгруппировать, посчитать агрегат, отсортировать, взять первые N:

```csharp
var top = orders
    .GroupBy(o => o.Customer)
    .Select(g => (Customer: g.Key, Total: g.Sum(o => o.Qty * o.Price)))
    .OrderByDescending(x => x.Total)
    .ThenBy(x => x.Customer)
    .Take(3)
    .ToList();
```

Для поиска по ключу после группировки удобен `ToDictionary(g => g.Key, g => …)` или `ToLookup`.

### Когда цикл лучше LINQ

LINQ хорош для преобразований «отфильтровать — сгруппировать — посчитать». Обычный цикл понятнее, когда есть **состояние между элементами** (предыдущий элемент, накопленная сумма с ранним выходом), или когда важна производительность горячего участка. На собеседовании можно сказать: «Напишу через LINQ, но если это горячий путь — перепишу циклом без лишних выделений».

```quiz
id: any-vs-count
type: choice
prompt: "Чем orders.Any(o => o.Total > 1000) лучше, чем orders.Count(o => o.Total > 1000) > 0?"
options:
  - "Any останавливается на первом подходящем, Count перебирает всю последовательность"
  - "Это одно и то же по скорости"
  - "Count не принимает условие"
  - "Any возвращает число"
answer: 0
explain: |
  На миллионе элементов, где подходящий — первый, разница — один шаг против миллиона.
variants:
  - prompt: "Нужно найти пользователя по email, и в системе email уникален. Почему Single(u => u.Email == email) может быть лучше, чем First(...)?"
    options:
      - "Single бросит исключение, если нашлось два пользователя — дубликат в данных не пройдёт незамеченным"
      - "Single быстрее First"
      - "First не работает со строками"
      - "Разницы нет"
    explain: |
      Цена — Single продолжает перебор после первого совпадения, чтобы убедиться, что второго нет.
```

```quiz
id: multiple-enum
type: output
prompt: Что выведет код?
code: |
  int calls = 0;
  var numbers = new List<int> { 1, 2, 3, 4 };
  var even = numbers.Where(n => { calls++; return n % 2 == 0; });
  Console.WriteLine(even.Count());
  Console.WriteLine(even.First());
  Console.WriteLine(calls);
answer: |
  2
  2
  6
explain: |
  `Count()` проходит все 4 элемента, `First()` выполняет запрос заново и останавливается на втором элементе — ещё 2 вызова. Итого 6. С `ToList()` было бы 4.
variants:
  - code: |
      int calls = 0;
      var numbers = new List<int> { 1, 2, 3, 4 };
      var even = numbers.Where(n => { calls++; return n % 2 == 0; }).ToList();
      Console.WriteLine(even.Count);
      Console.WriteLine(even.First());
      Console.WriteLine(calls);
    answer: |
      2
      2
      4
    explain: |
      `ToList()` выполняет запрос один раз — 4 вызова лямбды. Дальше работа идёт с готовым списком.
```

```quiz
id: tie-order
type: choice
prompt: "Отчёт сортирует клиентов по выручке, и у двоих выручка одинаковая. Как сделать порядок однозначным?"
options:
  - "Добавить второй ключ: OrderByDescending(x => x.Total).ThenBy(x => x.Name)"
  - "Вызвать OrderBy дважды подряд"
  - "Ничего, порядок и так всегда одинаковый"
  - "Перемешать список"
answer: 0
explain: |
  Второй `OrderBy` сортирует заново и отменяет первый ключ как главный. `ThenBy` сортирует внутри равных по первому ключу.
```

```quiz
id: deferred-change
type: output
prompt: Что выведет код?
code: |
  var list = new List<int> { 1, 2, 3 };
  var big = list.Where(x => x > 1);
  list.Add(10);
  Console.WriteLine(big.Count());
answer: "3"
explain: |
  Запрос выполняется при `Count()`, когда в списке уже есть 10: подходят 2, 3 и 10.
```

::::

::::part Задачи на отчёты

### Типичная задача «как на работе»

Многие задачи на собеседовании — маленький отчёт: дан список записей (заказы, логи, транзакции), нужно сгруппировать, посчитать и отсортировать. Проверяют аккуратность:

- **точная группа**: по чему группировать — по клиенту, по дню, по паре (клиент, месяц);
- **агрегат**: сумма, количество, среднее, максимум — и тип (`decimal` для денег, не `double`);
- **фильтр до или после группировки** (как `WHERE` и `HAVING` в SQL);
- **сортировка** с явным правилом для равных;
- **пустые группы**: нужен ли месяц без продаж с нулём.

### Даты и периоды

Для группировки по дням и месяцам берут ключ из даты: `o.Date.Date` (день), `(o.Date.Year, o.Date.Month)` (месяц). Если в отчёте должны быть все месяцы, даже пустые, — сначала строят полный список периодов, потом заполняют его из словаря сумм (`GetValueOrDefault`).

### Сравнение двух списков

Ещё одна частая задача — «что изменилось»: старый и новый список с `Id`. Словари по `Id` дают решение за O(n + m):

- есть в новом, нет в старом — добавлен;
- есть в старом, нет в новом — удалён;
- есть в обоих, но значения отличаются — изменён.

Двойной цикл с поиском по списку — O(n·m), на тысячах записей уже заметно.

:::level middle

### Большие данные и потоки

Если данных больше, чем помещается в память, отчёт считают **потоково**: `IEnumerable` (или `IAsyncEnumerable`) читается построчно, а в памяти держится только словарь агрегатов. `ToList()` в начале такого конвейера загружает всё и ломает потоковость. Для сортировки всего набора нужна внешняя сортировка или база данных — часто правильный ответ «посчитать это в SQL».

```quiz
id: streaming-report
type: choice
prompt: "Файл логов на 30 ГБ, нужно посчитать число ошибок по каждому сервису. Какой подход верный?"
options:
  - "Читать строки потоком (File.ReadLines) и обновлять Dictionary<сервис, int>; в памяти только словарь"
  - "File.ReadAllLines, потом GroupBy"
  - "Сначала ToList(), чтобы ускорить"
  - "Это невозможно на одном компьютере"
answer: 0
explain: |
  `File.ReadLines` возвращает ленивую последовательность, а `ReadAllLines` загружает весь файл в массив строк.
```

:::

```quiz
id: money-type
type: choice
prompt: "Какой тип выбрать для суммы выручки в отчёте?"
options:
  - "decimal: десятичная арифметика без ошибок округления двоичных дробей"
  - "double: он быстрее"
  - "float: он компактнее"
  - "int: копейки не важны"
answer: 0
explain: |
  `0.1 + 0.2` в `double` не равно `0.3` точно. Для денег — `decimal` (или целые копейки, если так договорились).
```

```quiz
id: empty-months
type: choice
prompt: "Отчёт по месяцам должен показывать все месяцы года, даже без продаж. Как это сделать?"
options:
  - "Посчитать суммы в словарь по месяцу, затем пройти по месяцам 1..12 и брать GetValueOrDefault(month)"
  - "GroupBy сам добавит пустые месяцы"
  - "Добавить фиктивные заказы с нулевой суммой"
  - "Это не задача отчёта"
answer: 0
explain: |
  `GroupBy` создаёт группы только для ключей, которые встретились в данных.
```

```quiz
id: diff-cost
type: choice
prompt: "Сравнение двух списков по Id через вложенный цикл занимает O(n·m). Как получить O(n + m)?"
options:
  - "Построить словари по Id и проверять наличие ключа"
  - "Отсортировать оба списка пузырьком"
  - "Сравнить списки через SequenceEqual"
  - "Это невозможно"
answer: 0
explain: |
  Построение словаря — O(n), каждая проверка — O(1) в среднем.
```

::::

::::practice

```quiz
id: report-task
type: code
lang: csharp
prompt: |
  Допишите метод `TopCustomers`: он возвращает `count` клиентов с наибольшей выручкой (`Qty * Price`) за указанный месяц `year`/`month`, в порядке убывания выручки, а при равной выручке — по имени по алфавиту (ordinal). Заказы других месяцев не учитываются. Результат — пары (клиент, выручка).
starter: |
  public record Order(string Customer, int Qty, decimal Price, DateTime Date);

  public static class Reports
  {
      public static List<(string Customer, decimal Total)> TopCustomers(IEnumerable<Order> orders, int year, int month, int count)
      {
      }
  }
tests: |
  var orders = new List<Order>
  {
      new("Bob", 2, 10m, new DateTime(2026, 3, 5)),
      new("Ann", 1, 15m, new DateTime(2026, 3, 9)),
      new("Cid", 1, 5m, new DateTime(2026, 3, 1)),
      new("Ann", 1, 5m, new DateTime(2026, 3, 28)),
      new("Dan", 10, 100m, new DateTime(2026, 4, 1)),
      new("Eve", 3, 2.5m, new DateTime(2026, 3, 31, 23, 59, 0)),
  };
  Assert.Equal(new List<(string, decimal)> { ("Ann", 20m), ("Bob", 20m) }, Reports.TopCustomers(orders, 2026, 3, 2));
  Assert.Equal(new List<(string, decimal)> { ("Ann", 20m), ("Bob", 20m), ("Eve", 7.5m), ("Cid", 5m) }, Reports.TopCustomers(orders, 2026, 3, 10));
  Assert.Equal(new List<(string, decimal)> { ("Dan", 1000m) }, Reports.TopCustomers(orders, 2026, 4, 3));
  Assert.Equal(new List<(string, decimal)>(), Reports.TopCustomers(orders, 2025, 3, 3));
solution: |
  public record Order(string Customer, int Qty, decimal Price, DateTime Date);

  public static class Reports
  {
      public static List<(string Customer, decimal Total)> TopCustomers(IEnumerable<Order> orders, int year, int month, int count)
      {
          return orders
              .Where(o => o.Date.Year == year && o.Date.Month == month)
              .GroupBy(o => o.Customer)
              .Select(g => (Customer: g.Key, Total: g.Sum(o => o.Qty * o.Price)))
              .OrderByDescending(x => x.Total)
              .ThenBy(x => x.Customer, StringComparer.Ordinal)
              .Take(count)
              .ToList();
      }
  }
explain: |
  Фильтр по месяцу идёт до группировки, как `WHERE` в SQL. Выручка в `decimal`. `ThenBy` с `StringComparer.Ordinal` делает порядок равных однозначным и независимым от культуры. Сложность — O(n log n) из-за сортировки групп.
variants:
  - prompt: |
      Допишите метод `Monthly`: он возвращает выручку (`Qty * Price`) по каждому месяцу года `year` — массив из 12 чисел, где индекс 0 — январь. Месяцы без заказов — `0`. Заказы других лет не учитываются.
    starter: |
      public record Order(string Customer, int Qty, decimal Price, DateTime Date);

      public static class Reports
      {
          public static decimal[] Monthly(IEnumerable<Order> orders, int year)
          {
          }
      }
    tests: |
      var orders = new List<Order>
      {
          new("A", 1, 10m, new DateTime(2026, 1, 15)),
          new("B", 2, 5m, new DateTime(2026, 1, 31)),
          new("C", 1, 7.5m, new DateTime(2026, 12, 1)),
          new("D", 9, 9m, new DateTime(2025, 12, 31)),
      };
      var result = Reports.Monthly(orders, 2026);
      Assert.Equal(12, result.Length);
      Assert.Equal(new[] { 20m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 7.5m }, result);
      Assert.Equal(new decimal[12], Reports.Monthly(new List<Order>(), 2026));
    solution: |
      public record Order(string Customer, int Qty, decimal Price, DateTime Date);

      public static class Reports
      {
          public static decimal[] Monthly(IEnumerable<Order> orders, int year)
          {
              var totals = new decimal[12];
              foreach (var o in orders)
              {
                  if (o.Date.Year == year)
                      totals[o.Date.Month - 1] += o.Qty * o.Price;
              }
              return totals;
          }
      }
    explain: |
      Ключи заранее известны (12 месяцев), поэтому массив проще словаря и сразу содержит нули для пустых месяцев. Один проход — O(n). `GroupBy` здесь пришлось бы дополнять пустыми месяцами.
```

```quiz
id: diff-task
type: code
lang: csharp
prompt: |
  Допишите метод `Compare`: он сравнивает старый и новый список товаров по `Id` и возвращает три отсортированных по возрастанию списка `Id`: добавленные (есть только в новом), удалённые (только в старом) и изменённые (есть в обоих, но запись отличается). Решение за O(n + m) без учёта сортировки ответа: тест использует по 50 000 записей.
starter: |
  public record Item(int Id, string Name, decimal Price);

  public static class Catalog
  {
      public static (List<int> Added, List<int> Removed, List<int> Changed) Compare(List<Item> before, List<Item> after)
      {
      }
  }
tests: |
  var before = new List<Item> { new(1, "Pen", 10m), new(2, "Cup", 5m), new(3, "Bag", 30m) };
  var after = new List<Item> { new(3, "Bag", 35m), new(1, "Pen", 10m), new(4, "Hat", 12m) };
  var (added, removed, changed) = Catalog.Compare(before, after);
  Assert.Equal(new List<int> { 4 }, added);
  Assert.Equal(new List<int> { 2 }, removed);
  Assert.Equal(new List<int> { 3 }, changed);
  var empty = Catalog.Compare(new List<Item>(), new List<Item> { new(7, "A", 1m), new(5, "B", 1m) });
  Assert.Equal(new List<int> { 5, 7 }, empty.Added);
  Assert.Equal(new List<int>(), empty.Removed);
  var big1 = Enumerable.Range(0, 50_000).Select(i => new Item(i, "x", i)).ToList();
  var big2 = Enumerable.Range(1, 50_000).Select(i => new Item(i, "x", i == 100 ? -1 : i)).ToList();
  var big = Catalog.Compare(big1, big2);
  Assert.Equal(new List<int> { 50_000 }, big.Added);
  Assert.Equal(new List<int> { 0 }, big.Removed);
  Assert.Equal(new List<int> { 100 }, big.Changed);
solution: |
  public record Item(int Id, string Name, decimal Price);

  public static class Catalog
  {
      public static (List<int> Added, List<int> Removed, List<int> Changed) Compare(List<Item> before, List<Item> after)
      {
          var old = before.ToDictionary(i => i.Id);
          var added = new List<int>();
          var changed = new List<int>();
          var seen = new HashSet<int>();
          foreach (var item in after)
          {
              seen.Add(item.Id);
              if (!old.TryGetValue(item.Id, out var previous))
                  added.Add(item.Id);
              else if (previous != item)
                  changed.Add(item.Id);
          }
          var removed = before.Where(i => !seen.Contains(i.Id)).Select(i => i.Id).ToList();
          added.Sort();
          removed.Sort();
          changed.Sort();
          return (added, removed, changed);
      }
  }
explain: |
  Словарь старых записей отвечает «был ли товар и каким» за O(1). Записи `record` сравниваются по значению, поэтому `previous != item` проверяет все поля сразу. Удалённые — те, чьих `Id` нет среди новых.
variants:
  - prompt: |
      Допишите метод `Stock`: он получает остатки на складе и список движений (`Sku`, `Delta`: плюс — приход, минус — расход) и возвращает новые остатки. Товары с нулевым остатком в результат не попадают. Если какой-то остаток уходит в минус — `InvalidOperationException` с артикулом в сообщении. Исходный словарь не меняется.
    starter: |
      public record Move(string Sku, int Delta);

      public static class Warehouse
      {
          public static Dictionary<string, int> Stock(Dictionary<string, int> start, List<Move> moves)
          {
          }
      }
    tests: |
      var start = new Dictionary<string, int> { ["A"] = 5, ["B"] = 1 };
      var result = Warehouse.Stock(start, new List<Move> { new("A", -2), new("C", 4), new("B", -1) });
      Assert.Equal(2, result.Count);
      Assert.Equal(3, result["A"]);
      Assert.Equal(4, result["C"]);
      Assert.False(result.ContainsKey("B"));
      Assert.Equal(1, start["B"]);
      var error = Assert.Throws<InvalidOperationException>(() => Warehouse.Stock(start, new List<Move> { new("A", -6) }));
      Assert.True(error.Message.Contains("A"));
      Assert.Equal(0, Warehouse.Stock(new Dictionary<string, int>(), new List<Move> { new("X", 2), new("X", -2) }).Count);
    solution: |
      public record Move(string Sku, int Delta);

      public static class Warehouse
      {
          public static Dictionary<string, int> Stock(Dictionary<string, int> start, List<Move> moves)
          {
              var stock = new Dictionary<string, int>(start);
              foreach (var move in moves)
              {
                  int value = stock.GetValueOrDefault(move.Sku) + move.Delta;
                  if (value < 0)
                      throw new InvalidOperationException($"Отрицательный остаток у {move.Sku}");
                  stock[move.Sku] = value;
              }
              foreach (var sku in stock.Where(p => p.Value == 0).Select(p => p.Key).ToList())
                  stock.Remove(sku);
              return stock;
          }
      }
    explain: |
      Копия словаря через конструктор защищает вход. `GetValueOrDefault` даёт 0 для нового товара. Нули удаляются в конце; ключи сначала собираются в список, потому что менять словарь во время его перебора нельзя.
```

::::

::::traps

- **Коллекцию выбирают по операциям**, а не по привычке: поиск в `List` — O(n).
- **Изменяемый класс как ключ** словаря без `Equals`/`GetHashCode`.
- **Повторное перечисление** ленивого запроса выполняет его заново.
- **`Count() > 0`** вместо `Any()`.
- **Нет правила для равных** значений при сортировке — добавьте `ThenBy`.
- **`double` для денег** — нужен `decimal`.
- **`GroupBy` не создаёт пустых групп** — пустые периоды заполняют отдельно.
- **Изменение словаря во время `foreach`** по нему — исключение.

::::

::::summary

```quiz
id: collections-recall
type: recall
prompt: Как решать задачи на коллекции и отчёты?
answer: |
  **Коллекция по операциям:** `List` — порядок и индекс; `HashSet` — «было ли»; `Dictionary` — по ключу и счётчики; `Queue`/`Stack` — порядок обработки; `Sorted*` — всегда отсортировано; `PriorityQueue` — минимум; комбинации (`Dictionary` + `LinkedList` для LRU, `Queue` для окна по времени). Ключ — неизменяемый, с равенством по значению (кортеж, `record`).
  **LINQ:** запрос ленивый — каждое перечисление выполняет заново, результат материализовать `ToList()`; `Any` вместо `Count() > 0`; `First`/`FirstOrDefault`/`Single`; сортировка с `ThenBy` для равных; цикл понятнее при состоянии между элементами.
  **Отчёты:** группа, агрегат в `decimal`, фильтр до/после группировки, сортировка с правилом для равных, пустые периоды из полного списка; сравнение списков — словари по `Id`, O(n + m).
  **Middle:** потоковая обработка (`File.ReadLines`, словарь агрегатов), без `ToList()` в начале.
```

::::

::::test

```quiz
id: test-hashset-contains
type: choice
part: "Выбор коллекции"
prompt: "Почему list.Contains(x) внутри цикла по другому списку из 100 000 элементов — плохая идея?"
options:
  - "Contains у List — O(n), всего выйдет O(n·m); HashSet даёт O(1) на проверку"
  - "Contains у List не работает"
  - "Contains меняет список"
  - "Это нормальное решение"
answer: 0
explain: |
  Скрытый цикл внутри `Contains` — частая причина медленных решений.
```

```quiz
id: test-lru-pair
type: choice
part: "Выбор коллекции"
prompt: "Какая пара коллекций даёт кэш LRU с поиском и обновлением «недавности» за O(1)?"
options:
  - "Dictionary<ключ, LinkedListNode> и LinkedList: словарь находит узел, список переставляет его в начало"
  - "List и сортировка по времени"
  - "Две очереди"
  - "SortedDictionary по ключу"
answer: 0
explain: |
  Удаление и вставка узла в связном списке — O(1), если узел уже найден.
```

```quiz
id: test-mutable-key
type: choice
part: "Выбор коллекции"
prompt: "Объект изменяемого класса положили ключом в Dictionary, потом изменили поле, от которого зависит GetHashCode. Что будет?"
options:
  - "Словарь, скорее всего, не найдёт запись: она лежит в корзине по старому хешу"
  - "Словарь сам переложит запись"
  - "Исключение при изменении поля"
  - "Ничего не изменится"
answer: 0
explain: |
  Поэтому ключи должны быть неизменяемыми.
```

```quiz
id: test-sorted-cost
type: choice
part: "Выбор коллекции"
prompt: "Какая сложность добавления в SortedDictionary?"
options:
  - "O(log n): внутри сбалансированное дерево"
  - "O(1)"
  - "O(n)"
  - "O(n log n)"
answer: 0
explain: |
  Порядок ключей стоит логарифма на каждую операцию — в отличие от O(1) у `Dictionary`.
```

```quiz
id: test-first-empty
type: choice
part: "LINQ без ловушек"
prompt: "Что произойдёт, если вызвать First(x => x.Id == 5), а такого элемента нет?"
options:
  - "InvalidOperationException"
  - "Вернётся null"
  - "Вернётся первый элемент"
  - "Вернётся default без ошибки"
answer: 0
explain: |
  Если отсутствие — нормальная ситуация, нужен `FirstOrDefault` и проверка на `null`.
```

```quiz
id: test-enum-twice
type: output
part: "LINQ без ловушек"
prompt: Что выведет код?
code: |
  int calls = 0;
  var query = new[] { 1, 2, 3 }.Select(x => { calls++; return x * 2; });
  foreach (var _ in query) { }
  foreach (var _ in query) { }
  Console.WriteLine(calls);
answer: "6"
explain: |
  Каждый `foreach` выполняет запрос заново: дважды по три вызова.
```

```quiz
id: test-thenby
type: choice
part: "LINQ без ловушек"
prompt: "Что делает list.OrderBy(x => x.City).OrderBy(x => x.Name)?"
options:
  - "Сортирует по Name; сортировка по City сохраняется только как порядок внутри одинаковых имён"
  - "Сортирует по City, а внутри — по Name"
  - "Ошибка компиляции"
  - "Сортирует только по City"
answer: 0
explain: |
  Второй `OrderBy` — новая основная сортировка. Устойчивость оставляет City «вторым» ключом, но обычно имели в виду `OrderBy(City).ThenBy(Name)`.
```

```quiz
id: test-loop-vs-linq
type: choice
part: "LINQ без ловушек"
prompt: "Когда обычный цикл понятнее LINQ?"
options:
  - "Когда нужен предыдущий элемент или накопленное состояние с ранним выходом"
  - "Всегда, LINQ нельзя использовать на собеседовании"
  - "Когда нужно отфильтровать список"
  - "Когда нужна сортировка"
answer: 0
explain: |
  LINQ описывает преобразования без состояния; состояние в лямбдах делает код запутанным.
```

```quiz
id: test-where-having
type: choice
part: "Задачи на отчёты"
prompt: "Нужно найти клиентов с суммой заказов больше 1000. Где ставить условие?"
options:
  - "После группировки: Where(g => g.Sum(...) > 1000) — это аналог HAVING"
  - "До группировки: Where(o => o.Total > 1000)"
  - "В OrderBy"
  - "В Select до GroupBy"
answer: 0
explain: |
  Условие до группировки отбирает отдельные заказы больше 1000, а не клиентов с большой суммой.
```

```quiz
id: test-group-key
type: choice
part: "Задачи на отчёты"
prompt: "Каким ключом сгруппировать заказы по месяцам за несколько лет?"
options:
  - "(o.Date.Year, o.Date.Month)"
  - "o.Date.Month"
  - "o.Date"
  - "o.Date.Day"
answer: 0
explain: |
  Только месяц склеит март 2025 и март 2026.
```

```quiz
id: test-decimal
type: output
part: "Задачи на отчёты"
prompt: Что выведет код?
code: |
  Console.WriteLine(0.1 + 0.2 == 0.3);
  Console.WriteLine(0.1m + 0.2m == 0.3m);
answer: |
  False
  True
explain: |
  `double` хранит двоичные дроби, и 0.1 в нём неточен. `decimal` хранит десятичные цифры.
```

```quiz
id: test-diff-record
type: choice
part: "Задачи на отчёты"
prompt: "Почему в задаче «что изменилось» удобно объявить товар как record?"
options:
  - "Записи сравниваются по значению всех полей, поэтому old != new сразу показывает изменение"
  - "record быстрее class в словаре"
  - "record нельзя изменить, поэтому изменений не бывает"
  - "Для record не нужен Id"
answer: 0
explain: |
  У обычного класса `!=` сравнивал бы ссылки, и все записи считались бы изменёнными.
```

```quiz
id: test-readlines
type: choice
part: "Задачи на отчёты"
level: middle
prompt: "Чем File.ReadLines отличается от File.ReadAllLines?"
options:
  - "ReadLines читает лениво, по строке за раз; ReadAllLines загружает весь файл в массив"
  - "Ничем"
  - "ReadLines читает только первую строку"
  - "ReadAllLines асинхронный"
answer: 0
explain: |
  Для больших файлов — `ReadLines` и потоковая обработка.
```

```quiz
id: test-sql-better
type: choice
part: "Задачи на отчёты"
level: middle
prompt: "Отчёт строится в C# по таблице на 50 млн строк: приложение загружает всё через ToList() и группирует. Что лучше предложить?"
options:
  - "Посчитать группировку в базе (GROUP BY) и забрать только итоговые строки"
  - "Добавить памяти серверу"
  - "Заменить ToList на ToArray"
  - "Распараллелить GroupBy"
answer: 0
explain: |
  База считает агрегаты рядом с данными и передаёт по сети только результат.
```

::::
