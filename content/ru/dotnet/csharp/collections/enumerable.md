---
id: csharp.collections.enumerable
title: IEnumerable, foreach и yield
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 6
requires: [csharp.collections.other]
quickCheck: [yield-lazy, yield-break, iterator-rerun, movenext-first]
testMinutes: 6
---

::::warmup

```quiz
id: yield-lazy
type: output
prompt: Что выведет код?
code: |
  var numbers = Numbers();
  Console.WriteLine("до перебора");
  foreach (int n in numbers)
      Console.WriteLine(n);

  IEnumerable<int> Numbers()
  {
      Console.WriteLine("старт");
      yield return 1;
      yield return 2;
  }
answer: |
  до перебора
  старт
  1
  2
explain: |
  Метод с `yield return` при вызове ничего не выполняет — он только создаёт объект-последовательность. Тело начинает работать, когда `foreach` запрашивает первый элемент.
variants:
  - code: |
      var numbers = Numbers();
      Console.WriteLine("до перебора");

      IEnumerable<int> Numbers()
      {
          Console.WriteLine("старт");
          yield return 1;
      }
    answer: "до перебора"
    explain: |
      Последовательность так и не перебрали, поэтому тело метода не выполнилось ни разу и «старт» не напечатан.
```

::::

::::part Как работает foreach

`foreach` одинаково перебирает массив, список, словарь и множество, хотя устроены они совсем по-разному. Как ему это удаётся? Все эти коллекции реализуют один интерфейс — **`IEnumerable<T>`** («то, что можно перебрать»).

В этом интерфейсе всего один метод — `GetEnumerator()`. Он возвращает вспомогательный объект — **перечислитель** (`IEnumerator<T>`), который и умеет ходить по элементам:

```csharp
public interface IEnumerator<T> : IDisposable
{
    bool MoveNext();    // перейти к следующему элементу; false — элементов больше нет
    T Current { get; }  // текущий элемент
}
```

Перечислитель похож на закладку в книге: он помнит, на каком элементе остановился. `MoveNext` сдвигает закладку на следующий элемент, а `Current` возвращает элемент под закладкой. Важная деталь: в самом начале закладка стоит **перед** первым элементом, поэтому сначала обязательно вызывают `MoveNext`, а уже потом читают `Current`.

Компилятор разворачивает `foreach` примерно так:

```csharp
foreach (var item in items)
    Console.WriteLine(item);

// превращается в:
using (var e = items.GetEnumerator())
{
    while (e.MoveNext())
    {
        var item = e.Current;
        Console.WriteLine(item);
    }
}
```

Отсюда несколько следствий:

- коллекция может быть **чем угодно**: массивом, списком, словарём, файлом, который читается построчно, или последовательностью, вычисляемой на ходу;
- `IEnumerable<T>` даёт только **перебор вперёд** — ни `Count`, ни индекса;
- перечислитель освобождается через `Dispose` даже при `break` или исключении — так `foreach` по строкам файла закрывает файл.

Строго говоря, `foreach` не требует интерфейса: достаточно метода `GetEnumerator()` с подходящими `MoveNext` и `Current`. Так `List<T>` отдаёт перечислитель-структуру без выделения памяти.

```quiz
id: movenext-first
type: choice
prompt: Что нужно сделать, прежде чем читать Current у только что полученного перечислителя?
options:
  - "Вызвать MoveNext: до этого перечислитель стоит перед первым элементом"
  - "Ничего, Current сразу указывает на первый элемент"
  - "Вызвать Reset"
  - "Вызвать Dispose"
answer: 0
explain: |
  `MoveNext` переводит курсор на первый элемент и возвращает `true`, если он есть. Цикл `while (e.MoveNext())` так и устроен.
```

::::

::::part yield return: свои последовательности

Допустим, нужна своя последовательность — например, чётные числа до заданного. Можно написать класс-перечислитель вручную: с `MoveNext`, `Current` и полями, где хранится, на каком числе мы остановились. Но это долго и скучно.

Вместо этого пишут **итератор** — обычный с виду метод, который возвращает `IEnumerable<T>` и выдаёт элементы по одному через **`yield return`**. Всю работу по превращению его в перечислитель компилятор делает сам.

```csharp
IEnumerable<int> Evens(int max)
{
    for (int i = 0; i <= max; i += 2)
        yield return i;  // отдать элемент и «заснуть» до следующего MoveNext
}

foreach (int n in Evens(6))
    Console.Write(n + " ");  // 0 2 4 6
```

Как это работает:

1. Вызов `Evens(6)` **не выполняет** тело — он возвращает объект-последовательность.
2. Первый `MoveNext` запускает тело до первого `yield return`, `Current` становится 0.
3. Следующий `MoveNext` **продолжает с того же места** — со следующей итерации цикла.
4. Когда тело дошло до конца или до **`yield break`**, `MoveNext` возвращает `false`.

![Как выполняется итератор](yield-flow.svg "Каждый MoveNext продолжает тело итератора до следующего yield return")

Метод «замораживается» между элементами: локальные переменные и позиция в коде сохраняются. Поэтому итератор может выдавать даже **бесконечную** последовательность — она вычисляется ровно настолько, насколько её перебирают:

```csharp
IEnumerable<int> Naturals()
{
    int n = 1;
    while (true)
        yield return n++;
}

foreach (int n in Naturals())
{
    if (n > 3) break;  // перебор остановился — бесконечный цикл тоже
    Console.Write(n);  // 123
}
```

**`yield break`** досрочно завершает последовательность:

```csharp
IEnumerable<string> Lines(string[] all)
{
    foreach (var line in all)
    {
        if (line == "END") yield break;
        yield return line;
    }
}
```

```quiz
id: yield-break
type: output
prompt: Что выведет код?
code: |
  Console.WriteLine(string.Join(",", UpTo(new[] { 3, 8, 1, 9, 2 })));

  IEnumerable<int> UpTo(int[] items)
  {
      foreach (int x in items)
      {
          if (x > 5) yield break;
          yield return x;
      }
  }
answer: "3"
explain: |
  `3` выдан, на `8` сработал `yield break` — последовательность закончилась, остальные элементы не рассматриваются.
variants:
  - code: |
      Console.WriteLine(string.Join(",", Skip(new[] { 3, 8, 1, 9, 2 })));

      IEnumerable<int> Skip(int[] items)
      {
          foreach (int x in items)
          {
              if (x > 5) continue;
              yield return x;
          }
      }
    answer: "3,1,2"
    explain: |
      `continue` лишь пропускает элемент, а последовательность продолжается. Завершил бы её `yield break`.
```

::::

::::part Отложенное выполнение и повторный перебор

Итератор вычисляет элементы **во время перебора**, а не при вызове. Это называется **отложенным (ленивым) выполнением**. У него три важных следствия.

**1. Каждый перебор запускает итератор заново.**

```csharp
var numbers = Count();
Console.WriteLine(numbers.Sum());    // перебор №1: «считаю» напечатано трижды
Console.WriteLine(numbers.Count());  // перебор №2: ещё трижды

IEnumerable<int> Count()
{
    for (int i = 1; i <= 3; i++)
    {
        Console.WriteLine("считаю");
        yield return i;
    }
}
```

Если итератор читает файл, ходит в базу или долго считает — вся работа повторится. Когда результат нужен несколько раз, его **материализуют**: `var list = Count().ToList();` — один перебор, дальше работа со списком.

**2. Проверки аргументов срабатывают поздно.** Даже код до первого `yield` выполняется только при первом `MoveNext`:

```csharp
IEnumerable<int> Repeat(int value, int times)
{
    if (times < 0)
        throw new ArgumentOutOfRangeException(nameof(times));  // бросится не при вызове
    for (int i = 0; i < times; i++)
        yield return value;
}

var seq = Repeat(1, -5);    // исключения нет
foreach (var x in seq) { }  // исключение здесь
```

Ошибку видно далеко от места, где передали неверный аргумент. Поэтому проверки выносят в обычный метод, который вызывает итератор: тогда исключение бросится сразу.

**3. Данные читаются в момент перебора.** Если итератор перебирает список, а список изменили между созданием последовательности и перебором, итератор увидит новое содержимое.

```quiz
id: iterator-rerun
type: output
prompt: Что выведет код? `Count()` и `First()` перебирают последовательность.
code: |
  int calls = 0;
  var items = Items();
  int total = items.Count();
  int first = items.First();
  Console.WriteLine(calls);

  IEnumerable<int> Items()
  {
      calls++;
      yield return 10;
      yield return 20;
  }
answer: "2"
explain: |
  Каждый перебор запускает итератор с начала, и `calls++` выполняется заново. `Count()` перебрал последовательность целиком, `First()` — начал перебор ещё раз. С `Items().ToList()` счётчик был бы 1.
variants:
  - code: |
      int calls = 0;
      var items = Items().ToList();
      int total = items.Count;
      int first = items[0];
      Console.WriteLine(calls);

      IEnumerable<int> Items()
      {
          calls++;
          yield return 10;
          yield return 20;
      }
    answer: "1"
    explain: |
      `ToList()` перебрал итератор один раз и сохранил элементы. Дальше работа идёт со списком, итератор больше не запускается.
```

```quiz
id: late-validation
type: output
prompt: Что выведет код?
code: |
  var seq = Repeat("x", -1);
  Console.WriteLine("создано");

  IEnumerable<string> Repeat(string value, int times)
  {
      if (times < 0)
          throw new ArgumentOutOfRangeException(nameof(times));
      for (int i = 0; i < times; i++)
          yield return value;
  }
answer: "создано"
explain: |
  Тело итератора, включая проверку, выполняется только при первом `MoveNext`. Последовательность не перебирали — исключения не было.
```

:::level middle

**Что генерирует компилятор.** Итератор превращается в класс, который называют машиной состояний. Поле `state` хранит, на каком `yield` метод остановился. Локальные переменные и параметры становятся полями класса, поэтому они не пропадают между вызовами. А `MoveNext` — это тело метода, разрезанное на куски: по значению `state` он прыгает к нужному куску и выполняет его до следующего `yield`. Если последовательность перебирают в первый раз в том же потоке, `GetEnumerator` возвращает тот же объект, иначе — копию.

**Ограничения итераторов.** `yield return` нельзя писать внутри `try` с `catch` (с `finally` — можно; `finally` выполнится при `Dispose`, то есть и при `break`). Нельзя `ref`- и `out`-параметры. Итератор не может быть `async` с `IEnumerable<T>` — для асинхронных последовательностей есть `IAsyncEnumerable<T>` и `await foreach`.

**Ручная реализация `IEnumerable<T>`.** Интерфейс наследует необобщённый `IEnumerable`, поэтому нужно реализовать два `GetEnumerator`; второй обычно явно и вызывает первый. Самый короткий способ — сделать обобщённый `GetEnumerator` итератором с `yield return`.

```quiz
id: finally-on-break
type: output
level: middle
prompt: Что выведет код?
code: |
  foreach (int n in Numbers())
  {
      Console.WriteLine(n);
      break;
  }

  IEnumerable<int> Numbers()
  {
      try
      {
          yield return 1;
          yield return 2;
      }
      finally
      {
          Console.WriteLine("очистка");
      }
  }
answer: |
  1
  очистка
explain: |
  `break` выходит из `foreach`, и тот вызывает `Dispose` у перечислителя. `Dispose` итератора выполняет его блок `finally`.
```

:::

::::

::::practice

```quiz
id: evens-task
type: code
lang: csharp
prompt: |
  Допишите итератор `MultiplesOf`: он лениво выдаёт числа, кратные `step`, от `step` до `max` включительно. Используйте `yield return`.
starter: |
  public static class Sequences
  {
      public static IEnumerable<int> MultiplesOf(int step, int max)
      {
      }
  }
tests: |
  Assert.Equal(new[] { 3, 6, 9 }, Sequences.MultiplesOf(3, 10));
  Assert.Equal(new[] { 5, 10 }, Sequences.MultiplesOf(5, 10));
  Assert.Equal(new int[0], Sequences.MultiplesOf(4, 3));
solution: |
  public static class Sequences
  {
      public static IEnumerable<int> MultiplesOf(int step, int max)
      {
          for (int n = step; n <= max; n += step)
              yield return n;
      }
  }
explain: |
  Каждый `yield return` отдаёт одно число и замораживает цикл до следующего запроса. Элементы вычисляются только при переборе.
variants:
  - prompt: |
      Допишите итератор `Fibonacci`: он лениво выдаёт первые `count` чисел Фибоначчи, начиная с 0 и 1: 0, 1, 1, 2, 3, 5… Используйте `yield return`.
    starter: |
      public static class Sequences
      {
          public static IEnumerable<long> Fibonacci(int count)
          {
          }
      }
    tests: |
      Assert.Equal(new long[] { 0, 1, 1, 2, 3, 5, 8 }, Sequences.Fibonacci(7));
      Assert.Equal(new long[] { 0 }, Sequences.Fibonacci(1));
      Assert.Equal(new long[0], Sequences.Fibonacci(0));
    solution: |
      public static class Sequences
      {
          public static IEnumerable<long> Fibonacci(int count)
          {
              long a = 0, b = 1;
              for (int i = 0; i < count; i++)
              {
                  yield return a;
                  (a, b) = (b, a + b);
              }
          }
      }
    explain: |
      Итератор хранит пару последних чисел между вызовами `MoveNext`. Кортеж обновляет обе переменные из старых значений.
```

```quiz
id: take-task
type: code
lang: csharp
prompt: |
  Допишите итератор `FirstN`: он выдаёт первые `n` элементов любой последовательности, а затем останавливается. Он должен работать и с бесконечной последовательностью `Naturals()` — значит, нельзя перебирать источник до конца.
starter: |
  public static class Sequences
  {
      public static IEnumerable<int> Naturals()
      {
          int n = 1;
          while (true)
              yield return n++;
      }

      public static IEnumerable<T> FirstN<T>(IEnumerable<T> source, int n)
      {
      }
  }
tests: |
  Assert.Equal(new[] { 1, 2, 3 }, Sequences.FirstN(Sequences.Naturals(), 3));
  Assert.Equal(new[] { "a", "b" }, Sequences.FirstN(new[] { "a", "b" }, 5));
  Assert.Equal(new int[0], Sequences.FirstN(Sequences.Naturals(), 0));
solution: |
  public static class Sequences
  {
      public static IEnumerable<int> Naturals()
      {
          int n = 1;
          while (true)
              yield return n++;
      }

      public static IEnumerable<T> FirstN<T>(IEnumerable<T> source, int n)
      {
          if (n <= 0)
              yield break;
          int taken = 0;
          foreach (var item in source)
          {
              yield return item;
              taken++;
              if (taken == n)
                  yield break;
          }
      }
  }
explain: |
  После `n` элементов `yield break` завершает последовательность, и `foreach` по источнику прекращается — бесконечный `Naturals` дальше не вычисляется. Проверка `n <= 0` до перебора не запрашивает у источника ни одного элемента.
```

::::

::::traps

- **Вызов итератора не выполняет его тело** — оно работает только при переборе.
- **Каждый перебор запускает итератор заново.** Нужен результат несколько раз — `ToList()`.
- **Исключения из проверок в итераторе бросаются при первом `MoveNext`**, а не при вызове.
- **`IEnumerable<T>` — только перебор вперёд:** нет `Count` и индекса без дополнительного перебора.
- **`yield break` завершает последовательность**, `continue` — только пропускает элемент.

::::

::::summary

```quiz
id: enumerable-recall
type: recall
prompt: Как работает foreach, что такое итератор с yield return и какие следствия у отложенного выполнения?
answer: |
  **`foreach`** вызывает `GetEnumerator()` у `IEnumerable<T>` и крутит `while (e.MoveNext())`, читая `Current`; перечислитель освобождается через `Dispose`, даже при `break`. До первого `MoveNext` он стоит перед первым элементом. `IEnumerable<T>` — только перебор вперёд.
  **Итератор** — метод, возвращающий `IEnumerable<T>`, с `yield return`. Компилятор делает из него машину состояний: вызов ничего не выполняет, каждый `MoveNext` продолжает тело до следующего `yield return`; `yield break` завершает последовательность. Так можно описывать даже бесконечные последовательности.
  **Отложенное выполнение**: элементы считаются при переборе, каждый перебор запускает итератор заново (дорогую работу материализуют через `ToList()`), проверки аргументов в итераторе срабатывают только при первом `MoveNext`, а данные читаются в момент перебора.
```

::::

::::test

```quiz
id: test-ienumerable-method
type: choice
part: "Как работает foreach"
prompt: Какой метод объявлен в интерфейсе IEnumerable<T>?
options:
  - "GetEnumerator"
  - "MoveNext"
  - "Count"
  - "Add"
answer: 0
explain: |
  `GetEnumerator` возвращает перечислитель, а уже у него есть `MoveNext` и `Current`.
```

```quiz
id: test-foreach-expansion
type: choice
part: "Как работает foreach"
prompt: Во что компилятор превращает foreach?
options:
  - "В получение перечислителя, цикл while (e.MoveNext()) с чтением e.Current и вызов Dispose в конце"
  - "В цикл for по индексам от 0 до Count"
  - "В рекурсивный вызов метода"
  - "В копирование коллекции в массив и перебор массива"
answer: 0
explain: |
  Поэтому `foreach` работает и с коллекциями без индекса и количества — например, с итераторами.
```

```quiz
id: test-enumerator-manual
type: output
part: "Как работает foreach"
prompt: Что выведет код?
code: |
  var e = new List<int> { 7, 8 }.GetEnumerator();
  e.MoveNext();
  e.MoveNext();
  Console.WriteLine($"{e.Current} {e.MoveNext()}");
answer: "8 False"
explain: |
  Два `MoveNext` переводят курсор на второй элемент. Третий вызов возвращает `false`: элементов больше нет.
```

```quiz
id: test-ienumerable-no-count
type: choice
part: "Как работает foreach"
prompt: Почему у переменной типа IEnumerable<T> нет свойства Count и индексатора?
options:
  - "Интерфейс обещает только перебор вперёд, а последовательность может вычисляться на ходу или быть бесконечной"
  - "Это ошибка в .NET, которую исправят"
  - "Count есть, но он всегда равен нулю"
  - "IEnumerable хранит элементы в обратном порядке"
answer: 0
explain: |
  Количество можно узнать только перебором — например, методом LINQ `Count()`, который пройдёт всю последовательность.
```

```quiz
id: test-iterator-not-run
type: choice
part: "yield return: свои последовательности"
prompt: Что происходит в момент вызова метода-итератора, например `var seq = ReadLines();`?
options:
  - "Создаётся объект-последовательность, тело метода ещё не выполняется"
  - "Метод выполняется целиком и сохраняет все элементы"
  - "Выполняется код до первого yield return"
  - "Ошибка компиляции, итератор нельзя присвоить переменной"
answer: 0
explain: |
  Тело начнёт работать при первом `MoveNext` — обычно когда последовательность перебирают.
```

```quiz
id: test-yield-state
type: output
part: "yield return: свои последовательности"
prompt: Что выведет код?
code: |
  foreach (var s in Steps())
      Console.Write(s);

  IEnumerable<string> Steps()
  {
      Console.Write("[");
      yield return "a";
      Console.Write("-");
      yield return "b";
      Console.Write("]");
  }
answer: "[a-b]"
explain: |
  Тело выполняется частями между `MoveNext`: до первого `yield` печатается `[`, затем цикл печатает `a`, затем выполняется код до второго `yield` и так далее. Последний `MoveNext` допечатывает `]` и возвращает `false`.
```

```quiz
id: test-infinite
type: output
part: "yield return: свои последовательности"
prompt: Что выведет код?
code: |
  int sum = 0;
  foreach (int p in Powers())
  {
      if (p > 20) break;
      sum += p;
  }
  Console.WriteLine(sum);

  IEnumerable<int> Powers()
  {
      int x = 1;
      while (true)
      {
          yield return x;
          x *= 2;
      }
  }
answer: "31"
explain: |
  Бесконечная последовательность вычисляется по требованию: 1 + 2 + 4 + 8 + 16 = 31, на 32 цикл прерывается, и итератор дальше не работает.
```

```quiz
id: test-yield-break-meaning
type: choice
part: "yield return: свои последовательности"
prompt: Что делает yield break в итераторе?
options:
  - "Завершает последовательность: следующий MoveNext вернёт false"
  - "Пропускает текущий элемент"
  - "Бросает исключение"
  - "Начинает последовательность заново"
answer: 0
explain: |
  Пропустить элемент можно обычным `continue` в цикле.
```

```quiz
id: test-rerun-cost
type: choice
part: "Отложенное выполнение и повторный перебор"
prompt: |
  Итератор `ReadOrders()` читает заказы из файла. Результат перебирают три раза. Как избежать троекратного чтения файла?
options:
  - "Один раз вызвать ToList() и работать со списком"
  - "Вызвать ReadOrders() один раз и сохранить в переменную IEnumerable"
  - "Перебирать через for вместо foreach"
  - "Никак, файл всегда читается при каждом переборе"
answer: 0
explain: |
  Переменная `IEnumerable` хранит не элементы, а «рецепт»: каждый перебор запустит чтение заново. `ToList()` выполняет его один раз.
```

```quiz
id: test-late-exception
type: choice
part: "Отложенное выполнение и повторный перебор"
prompt: Итератор проверяет аргумент и бросает исключение в первой строке тела. Когда исключение будет брошено?
options:
  - "При первом MoveNext, то есть когда последовательность начнут перебирать"
  - "Сразу при вызове метода"
  - "При компиляции"
  - "Никогда, итераторы не бросают исключений"
answer: 0
explain: |
  Всё тело итератора, включая проверки, выполняется лениво. Поэтому проверки выносят в обычный метод-обёртку.
```

```quiz
id: test-live-source
type: output
part: "Отложенное выполнение и повторный перебор"
prompt: Что выведет код?
code: |
  var list = new List<int> { 1, 2 };
  var doubled = Double(list);
  list.Add(3);
  Console.WriteLine(string.Join(",", doubled));

  IEnumerable<int> Double(List<int> items)
  {
      foreach (int x in items)
          yield return x * 2;
  }
answer: "2,4,6"
explain: |
  Итератор читает список в момент перебора, а не при вызове. К этому времени в списке уже три элемента.
```

```quiz
id: test-iasyncenumerable
type: choice
part: "Отложенное выполнение и повторный перебор"
level: middle
prompt: Что использовать для последовательности, элементы которой приходят асинхронно, например по сети?
options:
  - "IAsyncEnumerable<T> и await foreach"
  - "IEnumerable<T> с async перед методом"
  - "IEnumerator<T> с Thread.Sleep"
  - "Массив Task<T>[]"
answer: 0
explain: |
  Итератор с `IEnumerable<T>` не может быть асинхронным. `IAsyncEnumerable<T>` позволяет писать `await` и `yield return` в одном методе.
```

::::
