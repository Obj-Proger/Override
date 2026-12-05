---
id: csharp.delegates.linq
title: "LINQ: основы и отложенное выполнение"
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 4
requires: [csharp.delegates.events]
quickCheck: [deferred-source, pipeline-order, first-single, any-count]
testMinutes: 6
---

::::warmup

```quiz
id: deferred-source
type: output
prompt: Что выведет код?
code: |
  var numbers = new List<int> { 1, 2, 3 };
  var big = numbers.Where(n => n > 1);
  numbers.Add(10);
  Console.WriteLine(string.Join(",", big));
answer: "2,3,10"
explain: |
  `Where` не фильтрует сразу, а возвращает «рецепт» запроса. Фильтрация происходит при переборе, а к этому моменту в списке уже есть 10.
variants:
  - code: |
      var numbers = new List<int> { 1, 2, 3 };
      var big = numbers.Where(n => n > 1).ToList();
      numbers.Add(10);
      Console.WriteLine(string.Join(",", big));
    answer: "2,3"
    explain: |
      `ToList()` выполнил запрос сразу и сохранил результат в новый список. Добавление в исходный список на него уже не влияет.
```

::::

::::part Что такое LINQ

**LINQ** (Language Integrated Query) — набор методов для работы с последовательностями: фильтровать, преобразовывать, сортировать, искать, считать. Это **методы расширения** для `IEnumerable<T>` из пространства имён `System.Linq`, поэтому они есть у массивов, списков, словарей, множеств и любых итераторов.

Методы принимают делегаты — обычно лямбды — и возвращают новую последовательность, поэтому их выстраивают в **цепочку**:

```csharp
var people = new List<Person>
{
    new("Анна", 34, "Москва"),
    new("Борис", 19, "Казань"),
    new("Вера", 27, "Москва"),
    new("Глеб", 42, "Омск"),
};

List<string> names = people
    .Where(p => p.City == "Москва")  // отобрать
    .OrderBy(p => p.Age)             // отсортировать
    .Select(p => p.Name)             // преобразовать
    .ToList();                       // собрать в список
// [Вера, Анна]

record Person(string Name, int Age, string City);
```

Основные методы, которые возвращают последовательность:

| Метод | Что делает |
|---|---|
| `Where(x => условие)` | оставляет элементы, для которых условие истинно |
| `Select(x => новое)` | превращает каждый элемент в другой: `p => p.Name` |
| `OrderBy(x => ключ)`, `OrderByDescending` | сортирует по ключу |
| `ThenBy`, `ThenByDescending` | сортировка по следующему ключу при равенстве предыдущего |
| `Take(n)`, `Skip(n)` | первые `n` элементов / все, кроме первых `n` |
| `TakeWhile`, `SkipWhile` | брать / пропускать, пока условие истинно |
| `Distinct()` | убирает повторы |
| `Reverse()` | обратный порядок |
| `Concat(other)` | последовательность, затем другая |

Каждый метод **не меняет** исходную коллекцию — он создаёт новую последовательность. `people.OrderBy(...)` не сортирует `people`, в отличие от `List<T>.Sort`.

`Select` может использовать и индекс элемента: `Select((x, i) => $"{i}: {x}")`. А `OrderBy(...).OrderBy(...)` **не** даёт сортировку по двум ключам: второй `OrderBy` пересортирует всё заново. Для второго ключа есть `ThenBy`.

Ту же цепочку можно записать **синтаксисом запросов** — похожим на SQL. Компилятор превращает его в те же вызовы методов:

```csharp
var names = from p in people
            where p.City == "Москва"
            orderby p.Age
            select p.Name;
```

На практике чаще пишут цепочку методов: она короче, и не у всех методов есть ключевое слово в синтаксисе запросов.

```quiz
id: linq-chain
type: output
prompt: Что выведет код?
code: |
  int[] scores = { 72, 95, 60, 88, 95, 41 };
  var result = scores
      .Where(s => s >= 60)
      .Distinct()
      .OrderByDescending(s => s)
      .Take(3);
  Console.WriteLine(string.Join(" ", result));
answer: "95 88 72"
explain: |
  `Where` убирает 41, `Distinct` — второе 95, остаётся 72, 95, 60, 88. По убыванию: 95, 88, 72, 60, `Take(3)` берёт первые три.
variants:
  - code: |
      int[] scores = { 72, 95, 60, 88, 95, 41 };
      var result = scores
          .OrderBy(s => s)
          .Skip(2)
          .Select(s => s / 10);
      Console.WriteLine(string.Join(" ", result));
    answer: "7 8 9 9"
    explain: |
      По возрастанию: 41, 60, 72, 88, 95, 95. `Skip(2)` пропускает 41 и 60, `Select` делит нацело на 10.
```

```quiz
id: orderby-thenby
type: choice
prompt: Как отсортировать людей по городу, а в одном городе — по имени?
options:
  - "people.OrderBy(p => p.City).ThenBy(p => p.Name)"
  - "people.OrderBy(p => p.City).OrderBy(p => p.Name)"
  - "people.OrderBy(p => p.Name).ThenBy(p => p.City)"
  - "people.OrderBy(p => p.City + p.Name)"
answer: 0
explain: |
  `ThenBy` уточняет порядок внутри групп с одинаковым первым ключом. Второй `OrderBy` отсортировал бы всё заново по имени. Склейка строк ломается, когда названия городов разной длины.
```

::::

::::part Отложенное выполнение

Большинство методов LINQ работают как итераторы с `yield return`: вызов `Where` или `Select` **ничего не вычисляет**, а только создаёт объект-запрос. Вычисление начинается, когда результат **перебирают**. Это **отложенное (ленивое) выполнение**.

Методы делятся на две группы:

| Отложенные — возвращают `IEnumerable<T>` | Немедленные — перебирают сразу |
|---|---|
| `Where`, `Select`, `OrderBy`, `ThenBy`, `Take`, `Skip`, `Distinct`, `Reverse`, `Concat` | `ToList`, `ToArray`, `ToDictionary`, `ToHashSet` |
| | `Count`, `Sum`, `Min`, `Max`, `Average` |
| | `First`, `Single`, `Last`, `ElementAt`, `Any`, `All`, `Contains` |

Простое правило: если метод возвращает последовательность — он отложенный; если одно значение или коллекцию `List`, массив, словарь — немедленный. Перебор в `foreach` или `string.Join` тоже запускает запрос.

**Элементы идут по цепочке по одному.** Запрос не создаёт промежуточных списков: `foreach` просит у `Select` элемент, `Select` просит у `Where`, `Where` берёт из источника, пока не найдёт подходящий. Поэтому для каждого элемента сначала выполняется условие, потом преобразование, и только потом берётся следующий элемент:

```csharp
var query = new[] { 1, 2, 3 }
    .Where(n => { Console.Write($"W{n} "); return n != 2; })
    .Select(n => { Console.Write($"S{n} "); return n * 10; });

foreach (var x in query)
    Console.Write($"[{x}] ");
// W1 S1 [10] W2 W3 S3 [30]
```

![Конвейер LINQ](linq-pipeline.svg "foreach запрашивает элементы по одному, и каждый проходит всю цепочку прежде, чем возьмут следующий")

Отсюда `Take` может остановить даже бесконечную последовательность: когда взято нужное число элементов, источник больше не опрашивают.

Исключение — методы, которым нужны **все** элементы сразу: `OrderBy` не может выдать первый элемент, не увидев все, поэтому при первом запросе он забирает весь источник. То же у `Reverse`. Такие методы называют буферизующими, остальные — потоковыми.

**Следствия отложенного выполнения** — те же, что у итераторов:

1. **Запрос видит данные на момент перебора.** Изменили источник после создания запроса — перебор увидит изменения.
2. **Захваченные переменные читаются при переборе.** Если лямбда в `Where` использует переменную `min`, а её поменяли до перебора, фильтр возьмёт новое значение.
3. **Каждый перебор выполняет запрос заново.** `query.Count()` и потом `foreach (var x in query)` — две полные фильтрации. Если результат нужен несколько раз, его один раз **материализуют**: `var list = query.ToList();`.
4. **Ошибки появляются при переборе**, а не на строке с `Where`.

```quiz
id: pipeline-order
type: output
prompt: Что выведет код?
code: |
  var query = new[] { 5, 8, 3 }
      .Where(n => { Console.Write($"w{n} "); return n > 4; })
      .Select(n => { Console.Write($"s{n} "); return n; });
  Console.Write("| ");
  var first = query.First();
answer: "| w5 s5"
explain: |
  До `First()` запрос не выполнялся, поэтому сначала печатается `|`. `First()` просит один элемент: 5 проходит `Where` и `Select`, и перебор на этом останавливается — 8 и 3 даже не проверяются.
variants:
  - code: |
      var query = new[] { 5, 8, 3 }
          .Where(n => { Console.Write($"w{n} "); return n > 4; })
          .Select(n => { Console.Write($"s{n} "); return n; });
      Console.Write("| ");
      var all = query.ToList();
    answer: "| w5 s5 w8 s8 w3"
    explain: |
      `ToList()` перебирает весь запрос. Каждый элемент проходит цепочку до конца, прежде чем берётся следующий; 3 не проходит `Where`, поэтому `Select` для него не вызывается.
```

```quiz
id: captured-filter
type: output
prompt: Что выведет код?
code: |
  int min = 5;
  var query = new[] { 3, 6, 9 }.Where(n => n > min);
  min = 7;
  Console.WriteLine(query.Count());
  min = 0;
  Console.WriteLine(query.Count());
answer: |
  1
  3
explain: |
  Лямбда захватила переменную `min`, а запрос выполняется при каждом `Count()`. Первый раз фильтр `n > 7`, второй — `n > 0`.
```

```quiz
id: deferred-or-not
type: choice
prompt: Какой вызов сразу перебирает последовательность?
options:
  - "orders.Count(o => o.Paid)"
  - "orders.Where(o => o.Paid)"
  - "orders.Select(o => o.Total)"
  - "orders.OrderBy(o => o.Date)"
answer: 0
explain: |
  `Count` возвращает число, а не последовательность, поэтому должен перебрать элементы сразу. Остальные возвращают `IEnumerable<T>` и выполнятся только при переборе.
```

:::level middle

**Как устроены методы LINQ.** `Where` — по сути метод расширения-итератор:

```csharp
public static IEnumerable<T> Where<T>(this IEnumerable<T> source, Func<T, bool> predicate)
{
    foreach (var item in source)
        if (predicate(item))
            yield return item;
}
```

Настоящая реализация сложнее: проверка аргументов вынесена из итератора, чтобы `null` вместо источника давал исключение сразу, а для массивов и списков есть оптимизированные ветки (`Where` после `Where` объединяет условия, `Count()` у `ICollection<T>` берёт свойство `Count` без перебора).

**Синтаксис запросов — только перевод.** `from x in xs where ... select ...` компилятор переводит в вызовы `Where` и `Select`, а `let`, `join`, `group ... by`, `orderby ... descending` — в соответствующие методы. Если у типа есть подходящие методы `Where`/`Select`, синтаксис запросов работает и с ним.

**Устойчивая сортировка.** `OrderBy` сохраняет исходный порядок элементов с равными ключами, в отличие от `List<T>.Sort`. Поэтому `ThenBy` даёт предсказуемый результат.

```quiz
id: orderby-buffers
type: output
level: middle
prompt: Что выведет код?
code: |
  var query = new[] { 3, 1, 2 }
      .Select(n => { Console.Write($"s{n} "); return n; })
      .OrderBy(n => n);
  Console.Write("| ");
  Console.Write(query.First());
answer: "| s3 s1 s2 1"
explain: |
  `First()` просит один элемент, но `OrderBy` не может выдать минимальный, не увидев все: он забирает из `Select` всю последовательность и только потом отдаёт 1.
```

:::

::::

::::part Поиск элемента и проверки

Методы, которые возвращают **один элемент**, ищут первый, единственный или последний элемент, подходящий под условие (или любой, если условия нет). Различаются тем, что делают, когда подходящих элементов ни одного или несколько:

| Метод | Ни одного | Несколько |
|---|---|---|
| `First` | исключение | первый |
| `FirstOrDefault` | `default(T)` | первый |
| `Single` | исключение | исключение |
| `SingleOrDefault` | `default(T)` | исключение |
| `Last` | исключение | последний |
| `LastOrDefault` | `default(T)` | последний |

Исключение здесь — `InvalidOperationException`. Ещё есть `ElementAt(i)` — элемент по индексу, при выходе за границы `ArgumentOutOfRangeException`.

Как выбирать:

- **`First`** — нужен первый элемент, и он точно есть (иначе это ошибка программы);
- **`FirstOrDefault`** — элемента может не быть, это нормальная ситуация. Помните, что `default` для `int` — 0, а для ссылок — `null`: по результату `0` не понять, нашёлся ли элемент со значением 0;
- **`Single`** — элемент должен быть ровно один, например поиск по уникальному номеру. Второй найденный — признак ошибки в данных, и `Single` о ней сообщит. Зато `Single` всегда проверяет всю последовательность, а `First` останавливается на первом совпадении.

У `FirstOrDefault` можно задать своё значение по умолчанию: `numbers.FirstOrDefault(n => n > 100, -1)`.

**Проверки** возвращают `bool`:

```csharp
bool anyAdults = people.Any(p => p.Age >= 18);  // хотя бы один
bool notEmpty = people.Any();                   // есть ли элементы вообще
bool allAdults = people.All(p => p.Age >= 18);  // все (у пустой — true)
bool hasAnna = names.Contains("Анна");          // есть ли такой элемент
```

**`Any()` вместо `Count() > 0`.** `Any` останавливается на первом подходящем элементе, а `Count` перебирает всё — на длинной или ленивой последовательности это лишняя работа. У `List<T>` и массивов для количества есть свойство `Count` / `Length` — оно ничего не перебирает. Метод `Count()` нужен, когда количество правда нужно, а под рукой только `IEnumerable<T>`.

`All` для пустой последовательности возвращает `true`: нет ни одного элемента, который нарушал бы условие.

```quiz
id: first-single
type: choice
prompt: |
  Нужно найти пользователя по email. Email уникален, и если нашлись двое, это ошибка в данных, о которой нужно узнать. Если пользователя нет, вернуть `null`. Какой метод подходит?
options:
  - "SingleOrDefault"
  - "FirstOrDefault"
  - "First"
  - "Single"
answer: 0
explain: |
  `SingleOrDefault` вернёт `null`, если совпадений нет, и бросит исключение, если их больше одного. `FirstOrDefault` молча вернул бы первого из двух, а `First` и `Single` бросают исключение, когда пользователя нет.
variants:
  - prompt: |
      Нужно взять самый свежий заказ из списка, отсортированного по дате от новых к старым. Список никогда не бывает пустым. Какой метод подходит?
    options:
      - "First"
      - "Single"
      - "SingleOrDefault"
      - "Last"
    explain: |
      Нужен первый элемент, и он точно есть. `Single` бросил бы исключение, потому что заказов больше одного, а `Last` взял бы самый старый.
```

```quiz
id: first-default
type: output
prompt: Что выведет код?
code: |
  int[] numbers = { 4, 0, 7 };
  int a = numbers.FirstOrDefault(n => n > 5);
  int b = numbers.FirstOrDefault(n => n > 10);
  int c = numbers.FirstOrDefault(n => n < 1);
  Console.WriteLine($"{a} {b} {c}");
answer: "7 0 0"
explain: |
  Подходящего элемента больше 10 нет, поэтому вернулся `default(int)` — 0. Для `n < 1` нашёлся настоящий элемент 0: по результату эти случаи не различить.
variants:
  - code: |
      string[] names = { "Ира", "Олег", "Ия" };
      string? a = names.FirstOrDefault(n => n.StartsWith("И"));
      string? b = names.LastOrDefault(n => n.StartsWith("И"));
      string? c = names.FirstOrDefault(n => n.StartsWith("Я"));
      Console.WriteLine($"{a} {b} {c == null}");
    answer: "Ира Ия True"
    explain: |
      `FirstOrDefault` и `LastOrDefault` берут первое и последнее совпадение. Совпадений с «Я» нет — вернулся `default(string)`, то есть `null`.
```

```quiz
id: any-count
type: choice
prompt: Почему для проверки «есть ли хоть один просроченный заказ» лучше orders.Any(o => o.Overdue), чем orders.Count(o => o.Overdue) > 0?
options:
  - "Any останавливается на первом подходящем элементе, а Count перебирает все"
  - "Count не принимает условие"
  - "Count() > 0 не компилируется"
  - "Any работает только со списками, поэтому быстрее"
answer: 0
explain: |
  Результат одинаковый, но `Count` всегда проходит всю последовательность. На длинной коллекции или запросе к ленивому источнику разница большая.
variants:
  - prompt: Какое выражение проверяет, что в последовательности IEnumerable<int> items есть хотя бы один элемент, и не перебирает её целиком?
    options:
      - "items.Any()"
      - "items.Count() > 0"
      - "items.Count() != 0"
      - "items.ToList().Count > 0"
    explain: |
      `Any()` берёт первый элемент и сразу отвечает. `Count()` и `ToList()` проходят всю последовательность.
```

::::

::::practice

```quiz
id: filter-extension-task
type: code
lang: csharp
prompt: |
  Напишите свой аналог `Where`: метод расширения `Filter` лениво выдаёт элементы, для которых `keep` возвращает `true`. Вызов `Filter` не должен перебирать источник — только перебор результата. Используйте `yield return`, LINQ не используйте.
starter: |
  public static class SequenceExtensions
  {
      public static IEnumerable<T> Filter<T>(this IEnumerable<T> source, Func<T, bool> keep)
      {
      }
  }
tests: |
  Assert.Equal(new[] { 2, 4 }, new[] { 1, 2, 3, 4 }.Filter(n => n % 2 == 0).ToArray());
  int calls = 0;
  var query = new[] { 1, 2, 3 }.Filter(n => { calls++; return true; });
  Assert.Equal(0, calls);
  Assert.Equal(3, query.Count());
  Assert.Equal(3, calls);
  Assert.Equal(new string[0], new[] { "a" }.Filter(s => s.Length > 1).ToArray());
solution: |
  public static class SequenceExtensions
  {
      public static IEnumerable<T> Filter<T>(this IEnumerable<T> source, Func<T, bool> keep)
      {
          foreach (var item in source)
              if (keep(item))
                  yield return item;
      }
  }
explain: |
  Итератор с `yield return` выполняется только при переборе, поэтому сразу после вызова `Filter` условие не вызывалось ни разу. Так же устроен настоящий `Where`.
variants:
  - prompt: |
      Напишите свой аналог `Select`: метод расширения `Map` лениво превращает каждый элемент с помощью `change`. Вызов `Map` не должен перебирать источник — только перебор результата. Используйте `yield return`, LINQ не используйте.
    starter: |
      public static class SequenceExtensions
      {
          public static IEnumerable<TResult> Map<T, TResult>(this IEnumerable<T> source, Func<T, TResult> change)
          {
          }
      }
    tests: |
      Assert.Equal(new[] { "1!", "2!" }, new[] { 1, 2 }.Map(n => n + "!").ToArray());
      int calls = 0;
      var query = new[] { 1, 2, 3 }.Map(n => { calls++; return n * 2; });
      Assert.Equal(0, calls);
      Assert.Equal(2, query.First());
      Assert.Equal(1, calls);
    solution: |
      public static class SequenceExtensions
      {
          public static IEnumerable<TResult> Map<T, TResult>(this IEnumerable<T> source, Func<T, TResult> change)
          {
              foreach (var item in source)
                  yield return change(item);
          }
      }
    explain: |
      Итератор выполняется по требованию: `First()` попросил один элемент, и `change` вызвался ровно один раз. Так же устроен настоящий `Select`.
```

```quiz
id: top-students-task
type: code
lang: csharp
prompt: |
  Допишите метод `TopNames` с помощью LINQ: он возвращает имена не больше чем `count` студентов с баллом не ниже `passing`. Порядок — по баллу от большего к меньшему, при равном балле — по имени по алфавиту (`StringComparer.Ordinal`).
starter: |
  public record Student(string Name, int Score);

  public static class Ranking
  {
      public static List<string> TopNames(List<Student> students, int passing, int count)
      {
      }
  }
tests: |
  var s = new List<Student> { new("Вера", 80), new("Анна", 95), new("Борис", 80), new("Глеб", 50), new("Дина", 70) };
  Assert.Equal(new List<string> { "Анна", "Борис", "Вера" }, Ranking.TopNames(s, 60, 3));
  Assert.Equal(new List<string> { "Анна", "Борис", "Вера", "Дина" }, Ranking.TopNames(s, 60, 10));
  Assert.Equal(new List<string>(), Ranking.TopNames(s, 100, 3));
solution: |
  public record Student(string Name, int Score);

  public static class Ranking
  {
      public static List<string> TopNames(List<Student> students, int passing, int count)
      {
          return students
              .Where(s => s.Score >= passing)
              .OrderByDescending(s => s.Score)
              .ThenBy(s => s.Name, StringComparer.Ordinal)
              .Take(count)
              .Select(s => s.Name)
              .ToList();
      }
  }
explain: |
  Сначала отбор, потом сортировка по двум ключам через `ThenBy`, потом `Take`. `Select` в конце оставляет только имена, а `ToList` выполняет запрос.
variants:
  - prompt: |
      Допишите метод `LongWords` с помощью LINQ: он возвращает слова из `words` длиннее `minLength` символов, приведённые к нижнему регистру, без повторов, по алфавиту (`StringComparer.Ordinal`).
    starter: |
      public static class TextTools
      {
          public static List<string> LongWords(string[] words, int minLength)
          {
          }
      }
    tests: |
      var w = new[] { "Кот", "собака", "Слон", "СОБАКА", "ёж", "слон" };
      Assert.Equal(new List<string> { "слон", "собака" }, TextTools.LongWords(w, 3));
      Assert.Equal(new List<string> { "собака" }, TextTools.LongWords(w, 4));
      Assert.Equal(new List<string>(), TextTools.LongWords(w, 10));
    solution: |
      public static class TextTools
      {
          public static List<string> LongWords(string[] words, int minLength)
          {
              return words
                  .Where(w => w.Length > minLength)
                  .Select(w => w.ToLowerInvariant())
                  .Distinct()
                  .OrderBy(w => w, StringComparer.Ordinal)
                  .ToList();
          }
      }
    explain: |
      `Distinct` должен идти после приведения к нижнему регистру: иначе «собака» и «СОБАКА» останутся разными словами.
```

::::

::::traps

- **`Where`, `Select`, `OrderBy` ничего не вычисляют** — запрос выполняется при переборе. Изменения источника и захваченных переменных до перебора повлияют на результат.
- **Каждый перебор выполняет запрос заново.** Нужен результат несколько раз — `ToList()`.
- **LINQ не меняет исходную коллекцию**: `list.OrderBy(...)` не сортирует `list`.
- **Второй `OrderBy` сортирует заново** — для второго ключа `ThenBy`.
- **`First` и `Single` без совпадений бросают исключение**, `Single` — ещё и при нескольких совпадениях. `FirstOrDefault` возвращает `default`: для `int` это 0.
- **`Any()`, а не `Count() > 0`** — `Count` перебирает всё.

::::

::::summary

```quiz
id: linq-recall
type: recall
prompt: Что такое LINQ, какие методы отложенные, а какие немедленные, и как выбирать между First, FirstOrDefault и Single?
answer: |
  **LINQ** — методы расширения для `IEnumerable<T>` из `System.Linq`, принимающие делегаты: `Where`, `Select`, `OrderBy`/`ThenBy`, `Take`/`Skip`, `Distinct` и другие. Они не меняют источник, а возвращают новую последовательность, поэтому их выстраивают в цепочку. Синтаксис запросов `from ... where ... select` переводится в те же методы.
  **Отложенное выполнение:** методы, возвращающие последовательность, только строят запрос; выполняется он при переборе — `foreach`, `ToList`, `Count`, `First` и других методах, возвращающих значение или коллекцию. Элементы проходят цепочку по одному; `OrderBy` и `Reverse` сначала забирают всё. Запрос видит данные и захваченные переменные на момент перебора, каждый перебор выполняет его заново — результат, нужный несколько раз, материализуют `ToList()`.
  **Поиск:** `First` — первый, без совпадений исключение; `FirstOrDefault` — без совпадений `default(T)`; `Single` — ровно один, иначе исключение; `SingleOrDefault` — ноль или один. Проверки: `Any` (останавливается на первом совпадении, лучше `Count() > 0`), `All` (у пустой — `true`), `Contains`.
```

::::

::::test

```quiz
id: test-linq-what
type: choice
part: "Что такое LINQ"
prompt: Почему методы LINQ доступны и у массива, и у List<T>, и у HashSet<T>?
options:
  - "Это методы расширения для IEnumerable<T>, а все эти коллекции его реализуют"
  - "Каждая коллекция реализует методы LINQ сама"
  - "LINQ работает только с массивами, остальные коллекции превращаются в массив"
  - "Это методы класса Object"
answer: 0
explain: |
  Методы объявлены в статическом классе `Enumerable` пространства имён `System.Linq` как расширения `IEnumerable<T>`.
```

```quiz
id: test-orderby-source
type: output
part: "Что такое LINQ"
prompt: Что выведет код?
code: |
  var list = new List<int> { 3, 1, 2 };
  var sorted = list.OrderBy(n => n).ToList();
  list.Sort((a, b) => b.CompareTo(a));
  Console.WriteLine($"{string.Join("", sorted)} {string.Join("", list)}");
answer: "123 321"
explain: |
  `OrderBy` не меняет `list`, а создаёт новую последовательность, и `ToList` сохранил её. `List<T>.Sort` сортирует сам список — по убыванию.
variants:
  - code: |
      var list = new List<int> { 3, 1, 2 };
      list.OrderBy(n => n);
      Console.WriteLine(string.Join("", list));
    answer: "312"
    explain: |
      `OrderBy` не меняет исходный список: он возвращает новую последовательность, а её результат здесь просто отброшен.
```

```quiz
id: test-select-where
type: output
part: "Что такое LINQ"
prompt: Что выведет код?
code: |
  string[] words = { "дом", "окно", "кот", "стол", "ум" };
  var result = words
      .Where(w => w.Length == 3)
      .Select(w => w.ToUpper());
  Console.WriteLine(string.Join(",", result));
answer: "ДОМ,КОТ"
explain: |
  `Where` оставляет слова из трёх букв, `Select` переводит каждое в верхний регистр. Порядок исходный.
variants:
  - code: |
      string[] words = { "дом", "окно", "кот", "стол", "ум" };
      var result = words
          .Select(w => w.Length)
          .Where(n => n > 2)
          .Distinct();
      Console.WriteLine(string.Join(",", result));
    answer: "3,4"
    explain: |
      `Select` превращает слова в длины 3, 4, 3, 4, 2, `Where` убирает 2, `Distinct` — повторы с сохранением порядка первого появления.
```

```quiz
id: test-takewhile
type: output
part: "Что такое LINQ"
prompt: Что выведет код?
code: |
  int[] temps = { 18, 21, 25, 19, 30 };
  Console.WriteLine(string.Join(" ", temps.TakeWhile(t => t < 24)));
  Console.WriteLine(string.Join(" ", temps.Where(t => t < 24)));
answer: |
  18 21
  18 21 19
explain: |
  `TakeWhile` берёт элементы, пока условие истинно, и останавливается на первом неподходящем (25). `Where` проверяет все элементы.
```

```quiz
id: test-deferred-when
type: choice
part: "Отложенное выполнение"
prompt: |
  Когда выполнится фильтрация в коде `var adults = people.Where(p => p.Age >= 18);`?
options:
  - "Когда adults начнут перебирать: в foreach, ToList, Count и т. п."
  - "Сразу в этой строке"
  - "При компиляции"
  - "Когда в people добавят новый элемент"
answer: 0
explain: |
  `Where` возвращает объект-запрос. Он выполняется при каждом переборе и видит людей, которые есть в списке в этот момент.
```

```quiz
id: test-rerun-query
type: output
part: "Отложенное выполнение"
prompt: Что выведет код?
code: |
  int checks = 0;
  var query = new[] { 1, 2, 3, 4 }.Where(n => { checks++; return n % 2 == 0; });
  int count = query.Count();
  int sum = query.Sum();
  Console.WriteLine(checks);
answer: "8"
explain: |
  Запрос выполняется при каждом переборе: `Count()` проверил 4 элемента, `Sum()` — ещё 4. С `.ToList()` в конце первой строки было бы 4.
variants:
  - code: |
      int checks = 0;
      var query = new[] { 1, 2, 3, 4 }.Where(n => { checks++; return n % 2 == 0; }).ToList();
      int count = query.Count;
      int sum = query.Sum();
      Console.WriteLine(checks);
    answer: "4"
    explain: |
      `ToList()` выполнил фильтрацию один раз и сохранил результат. `Count` и `Sum` работают уже со списком из двух чисел.
```

```quiz
id: test-take-infinite
type: output
part: "Отложенное выполнение"
prompt: Что выведет код?
code: |
  Console.WriteLine(string.Join(",", Naturals().Where(n => n % 3 == 0).Take(3)));

  IEnumerable<int> Naturals()
  {
      for (int n = 1; ; n++)
          yield return n;
  }
answer: "3,6,9"
explain: |
  Элементы идут по цепочке по одному. Когда `Take` получил три элемента, перебор останавливается, и бесконечная последовательность дальше не вычисляется.
```

```quiz
id: test-immediate-list
type: choice
part: "Отложенное выполнение"
prompt: Какой из методов отложенный?
options:
  - "Skip"
  - "ToArray"
  - "Sum"
  - "Any"
answer: 0
explain: |
  `Skip` возвращает последовательность и выполняется при переборе. Остальные возвращают массив, число или `bool` и поэтому перебирают источник сразу.
```

```quiz
id: test-single-many
type: output
part: "Поиск элемента и проверки"
prompt: Что выведет код?
code: |
  int[] ids = { 4, 7, 7, 9 };
  try
  {
      Console.Write(ids.First(n => n == 7) + " ");
      Console.Write(ids.Single(n => n == 7) + " ");
  }
  catch (InvalidOperationException)
  {
      Console.Write("ошибка");
  }
answer: "7 ошибка"
explain: |
  `First` возвращает первое совпадение. `Single` требует ровно одно, а семёрок две — исключение.
variants:
  - code: |
      int[] ids = { 4, 7, 7, 9 };
      try
      {
          Console.Write(ids.SingleOrDefault(n => n == 5) + " ");
          Console.Write(ids.Single(n => n == 9) + " ");
          Console.Write(ids.First(n => n > 10) + " ");
      }
      catch (InvalidOperationException)
      {
          Console.Write("ошибка");
      }
    answer: "0 9 ошибка"
    explain: |
      `SingleOrDefault` без совпадений возвращает 0. Девятка одна — `Single` её возвращает. `First` без совпадений бросает исключение.
```

```quiz
id: test-all-empty
type: output
part: "Поиск элемента и проверки"
prompt: Что выведет код?
code: |
  var empty = new List<int>();
  Console.WriteLine($"{empty.Any()} {empty.All(n => n > 100)} {empty.Contains(0)}");
answer: "False True False"
explain: |
  У пустой коллекции нет элементов, поэтому `Any` ложно и `Contains` ложно. `All` истинно: нет ни одного элемента, нарушающего условие.
```

```quiz
id: test-firstordefault-zero
type: choice
part: "Поиск элемента и проверки"
prompt: |
  `int x = numbers.FirstOrDefault(n => n < 10);` вернул 0. Что из этого следует?
options:
  - "Либо подходящих элементов нет, либо первый подходящий равен 0 — по результату не различить"
  - "Подходящих элементов точно нет"
  - "В numbers точно есть ноль"
  - "numbers пуста"
answer: 0
explain: |
  Для `int` значение по умолчанию — 0. Если важно отличать «нет элемента», используют `Any`, `FirstOrDefault` со своим значением по умолчанию или ищут в последовательности `int?`.
```

```quiz
id: test-count-property
type: choice
part: "Поиск элемента и проверки"
prompt: Как проверить, что List<string> names не пуст, быстрее всего?
options:
  - "names.Count > 0"
  - "names.Count() > 0"
  - "names.ToArray().Length > 0"
  - "names.Where(n => true).Any()"
answer: 0
explain: |
  У списка количество хранится в свойстве `Count`, его чтение ничего не перебирает. `names.Any()` тоже годится, а `ToArray` копирует весь список.
```

```quiz
id: test-query-syntax
type: choice
part: "Отложенное выполнение"
level: middle
prompt: |
  Во что компилятор превращает `from p in people where p.Age > 30 select p.Name`?
options:
  - "people.Where(p => p.Age > 30).Select(p => p.Name)"
  - "В SQL-запрос к базе данных"
  - "В цикл for с индексами"
  - "people.Select(p => p.Name).Where(p => p.Age > 30)"
answer: 0
explain: |
  Синтаксис запросов — только другая запись вызовов методов: выполняется он так же лениво.
```

```quiz
id: test-stable-sort
type: output
part: "Отложенное выполнение"
level: middle
prompt: Что выведет код?
code: |
  string[] words = { "бук", "ель", "дуб", "ива" };
  var result = words.OrderBy(w => w.Length);
  Console.WriteLine(string.Join(",", result));
answer: "бук,ель,дуб,ива"
explain: |
  У всех слов длина 3, ключи равны. `OrderBy` — устойчивая сортировка: элементы с равными ключами сохраняют исходный порядок.
```

::::
