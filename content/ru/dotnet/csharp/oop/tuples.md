---
id: csharp.oop.tuples
title: Кортежи, деконструкция и анонимные типы
level: junior
tracks: [backend, fullstack]
minutes: 25
order: 13
requires: [csharp.oop.records]
quickCheck: [tuple-names, tuple-swap, tuple-equality, anonymous-equality]
testMinutes: 6
---

::::warmup

```quiz
id: tuple-swap
type: output
prompt: Что выведет код?
code: |
  int a = 1, b = 2;
  (a, b) = (b, a);
  Console.WriteLine($"{a} {b}");
answer: "2 1"
explain: |
  Справа создаётся кортеж из текущих значений `(2, 1)`, затем он разбирается в `a` и `b`. Так переменные меняются местами без временной переменной.
variants:
  - code: |
      int a = 1, b = 2, c = 3;
      (a, b, c) = (c, a, b);
      Console.WriteLine($"{a} {b} {c}");
    answer: "3 1 2"
    explain: |
      Сначала вычисляется весь кортеж справа из старых значений — `(3, 1, 2)`, — потом он раскладывается по переменным.
```

::::

::::part Кортежи

**Кортеж** — несколько значений, сгруппированных в одно, без объявления отдельного типа. Записывается в круглых скобках:

```csharp
(string, int) pair = ("Анна", 30);
Console.WriteLine(pair.Item1);  // Анна

(string Name, int Age) person = ("Анна", 30);
Console.WriteLine(person.Name);  // Анна: у элементов есть имена

var point = (X: 3, Y: 4);              // имена можно задать прямо в значении
Console.WriteLine(point.X + point.Y);  // 7
```

Без имён элементы называются `Item1`, `Item2` и так далее; с именами доступны оба варианта.

Главное применение — **вернуть из метода несколько значений** без `out`-параметров и без отдельного класса:

```csharp
(int Min, int Max) Range(int[] numbers)
{
    int min = numbers[0], max = numbers[0];
    foreach (int n in numbers)
    {
        if (n < min) min = n;
        if (n > max) max = n;
    }
    return (min, max);
}

var range = Range(new[] { 4, 9, 1 });
Console.WriteLine($"{range.Min}..{range.Max}");  // 1..9
```

Что важно знать о кортежах:

- это **структура** `ValueTuple`: копируется при присваивании, а её элементы — изменяемые публичные поля (`point.X = 10` работает);
- кортежи сравниваются через `==` и `!=` поэлементно: `(1, "a") == (1, "a")` — `true`;
- **имена элементов существуют только для компилятора.** Тип `(string Name, int Age)` во время выполнения — просто `ValueTuple<string, int>`, поэтому кортежи с разными именами, но теми же типами, совместимы.

Кортеж хорош для временной группы значений внутри метода или для возврата пары результатов. Если та же группа гуляет по программе и у неё есть смысл — «адрес», «диапазон дат», — лучше объявить `record`.

```quiz
id: tuple-names
type: output
prompt: Что выведет код?
code: |
  var size = (Width: 1920, Height: 1080);
  Console.WriteLine(size.Item2);
answer: "1080"
explain: |
  Имена `Width` и `Height` — удобство для компилятора. Элементы по-прежнему доступны как `Item1` и `Item2`.
variants:
  - code: |
      (string City, int Year) founded = ("Казань", 1005);
      Console.WriteLine(founded.Item1);
    answer: "Казань"
    explain: |
      `Item1` — первый элемент, у которого есть и имя `City`.
```

```quiz
id: tuple-equality
type: output
prompt: Что выведет код?
code: |
  var a = (Name: "Анна", Age: 30);
  var b = (Login: "Анна", Years: 30);
  Console.WriteLine(a == b);
answer: "True"
explain: |
  Кортежи сравниваются поэлементно по значениям. Имена элементов на сравнение не влияют.
variants:
  - code: |
      var a = (1, "a");
      var b = (1, "b");
      Console.WriteLine(a != b);
    answer: "True"
    explain: |
      Вторые элементы различаются, значит, кортежи не равны и `!=` даёт `True`.
```

::::

::::part Деконструкция

**Деконструкция** — разбор составного значения на отдельные переменные одной строкой:

```csharp
var (min, max) = Range(new[] { 4, 9, 1 });  // min = 1, max = 9
(string name, int age) = ("Анна", 30);      // типы можно указать явно

(int x, int y) = (1, 2);
(x, y) = (y, x);  // обмен значениями
```

Ненужные элементы пропускают **отбрасыванием** `_`:

```csharp
var (_, max2) = Range(new[] { 4, 9, 1 });  // минимум не нужен
```

Деконструировать можно не только кортежи. Позиционные записи получают метод `Deconstruct` автоматически, а в свой класс его можно добавить:

```csharp
public class Address
{
    public string City { get; init; } = "";
    public string Street { get; init; } = "";

    public void Deconstruct(out string city, out string street)
    {
        city = City;
        street = Street;
    }
}

var home = new Address { City = "Казань", Street = "Баумана" };
var (city, street) = home;  // компилятор вызвал Deconstruct
```

Метод обязательно называется `Deconstruct`, возвращает `void` и отдаёт значения через `out`-параметры. Их количество определяет, на сколько переменных разбирается объект.

```quiz
id: deconstruct-discard
type: output
prompt: Что выведет код?
code: |
  var (_, _, year) = Parse();
  Console.WriteLine(year);

  (int Day, int Month, int Year) Parse() => (12, 4, 1961);
answer: "1961"
explain: |
  Первые два элемента отброшены через `_`, третий попал в `year`.
variants:
  - code: |
      var (day, _, _) = Parse();
      Console.WriteLine(day);

      (int Day, int Month, int Year) Parse() => (12, 4, 1961);
    answer: "12"
    explain: |
      Взят только первый элемент, остальные отброшены.
```

```quiz
id: deconstruct-signature
type: find-bug
prompt: |
  Код не компилируется: объект нельзя разобрать на переменные. В какой строке ошибка?
code: |
  var (w, h) = new Size { Width = 3, Height = 4 };
  Console.WriteLine(w * h);

  class Size
  {
      public int Width { get; init; }
      public int Height { get; init; }

      public (int, int) Deconstruct() => (Width, Height);
  }
answer: [1, 9]
explain: |
  Деконструкция ищет метод `Deconstruct`, который возвращает `void` и отдаёт значения через `out`-параметры: `public void Deconstruct(out int w, out int h)`. Метод, возвращающий кортеж, для неё не подходит. Компилятор сообщит об ошибке в строке 1, где объект разбирают, а исправлять нужно объявление в строке 9 — засчитываются обе.
```

::::

::::part Анонимные типы

**Анонимный тип** — объект с набором свойств, тип которого компилятор создаёт сам. Пишется через `new` без имени типа:

```csharp
var user = new { Name = "Анна", Age = 30 };
Console.WriteLine(user.Name);  // Анна
Console.WriteLine(user);       // { Name = Анна, Age = 30 }

string city = "Казань";
var place = new { city, Population = 1_300_000 };  // имя свойства взято из переменной: place.city
```

Особенности:

- это **класс**, свойства только для чтения;
- у типа нет имени, поэтому переменную объявляют через `var`, а из метода такой объект с типом не вернуть — он живёт внутри метода;
- `Equals` и `GetHashCode` сравнивают свойства по значению, а **`==` сравнивает ссылки**: оператор у анонимных типов не перегружен;
- два анонимных объекта с одинаковыми именами и типами свойств в том же порядке — одного типа.

Главное место анонимных типов — запросы LINQ, где из объекта нужно выбрать пару полей: `orders.Select(o => new { o.Id, o.Total })`. Для данных, которые передаются между методами, используют `record` или кортеж.

```quiz
id: anonymous-equality
type: output
prompt: Что выведет код? `Console.Write` печатает без перевода строки.
code: |
  var a = new { Id = 1, Name = "чай" };
  var b = new { Id = 1, Name = "чай" };
  Console.Write(a.Equals(b));
  Console.Write(" ");
  Console.Write(a == b);
answer: "True False"
explain: |
  `Equals` анонимного типа сравнивает свойства по значению. Оператор `==` не перегружен и сравнивает ссылки, а это два разных объекта.
```

:::level middle

**`ValueTuple` и старый `Tuple`.** Кортежи в скобках — это `System.ValueTuple<...>`: структура с изменяемыми полями. Есть и старый `System.Tuple<...>` (до C# 7): класс, неизменяемый, только `Item1`, `Item2` без имён. В новом коде его не используют.

**Куда деваются имена.** В метаданных метода, который возвращает `(int Min, int Max)`, имена сохраняются атрибутом `TupleElementNames`, поэтому другие сборки их видят. Но во время выполнения и рефлексия, и сериализаторы видят только `Item1`, `Item2`: кортеж в JSON превратится в `{"Item1":1,"Item2":9}`, а не в `{"Min":1,"Max":9}`. Для API и сериализации нужны записи или классы.

**Больше семи элементов.** `ValueTuple` хранит до семи элементов, восьмым идёт вложенный кортеж (`Rest`). Компилятор это скрывает, но кортеж на восемь значений — верный признак, что нужен свой тип.

```quiz
id: tuple-json
type: choice
level: middle
prompt: |
  Метод API возвращает кортеж `(int Min, int Max)`, и он сериализуется в JSON. Какие имена полей окажутся в JSON?
options:
  - "Item1 и Item2: имена элементов кортежа во время выполнения недоступны"
  - "Min и Max"
  - "min и max"
  - "Value1 и Value2"
answer: 0
explain: |
  Имена элементов кортежа — информация для компилятора. Сериализатор видит поля `ValueTuple` — `Item1` и `Item2`. Поэтому в API возвращают записи или классы.
```

:::

::::

::::practice

```quiz
id: minmax-task
type: code
lang: csharp
prompt: |
  Допишите метод `MinMax`: он возвращает кортеж с наименьшим и наибольшим элементами непустого массива. Элементы кортежа называются `Min` и `Max`.
starter: |
  public static class Stats
  {
      public static (int Min, int Max) MinMax(int[] numbers)
      {
      }
  }
tests: |
  var (min, max) = Stats.MinMax(new[] { 4, -2, 9, 0 });
  Assert.Equal(-2, min);
  Assert.Equal(9, max);
  Assert.Equal(7, Stats.MinMax(new[] { 7 }).Max);
  Assert.Equal(7, Stats.MinMax(new[] { 7 }).Min);
solution: |
  public static class Stats
  {
      public static (int Min, int Max) MinMax(int[] numbers)
      {
          int min = numbers[0], max = numbers[0];
          foreach (int n in numbers)
          {
              if (n < min) min = n;
              if (n > max) max = n;
          }
          return (min, max);
      }
  }
explain: |
  Кортеж позволяет вернуть два значения без `out`-параметров. Вызывающий код может разобрать его деконструкцией или обращаться к элементам по именам.
variants:
  - prompt: |
      Допишите метод `Divide`: он возвращает кортеж из частного и остатка от целочисленного деления `a` на `b` (`b` не равно нулю). Элементы кортежа называются `Quotient` и `Remainder`.
    starter: |
      public static class MathTools
      {
          public static (int Quotient, int Remainder) Divide(int a, int b)
          {
          }
      }
    tests: |
      var (q, r) = MathTools.Divide(17, 5);
      Assert.Equal(3, q);
      Assert.Equal(2, r);
      Assert.Equal(0, MathTools.Divide(10, 5).Remainder);
      Assert.Equal(-3, MathTools.Divide(-17, 5).Quotient);
    solution: |
      public static class MathTools
      {
          public static (int Quotient, int Remainder) Divide(int a, int b) => (a / b, a % b);
      }
    explain: |
      Оба результата возвращаются одним кортежем. Целочисленное деление отбрасывает дробную часть к нулю, поэтому `-17 / 5` даёт `-3`.
```

```quiz
id: deconstruct-task
type: code
lang: csharp
prompt: |
  Добавьте в класс `Interval` метод `Deconstruct`, чтобы его можно было разобрать на начало и конец: `var (from, to) = interval;`.
starter: |
  public class Interval
  {
      public int From { get; }
      public int To { get; }

      public Interval(int from, int to)
      {
          From = from;
          To = to;
      }

      public void Deconstruct(out int from, out int to)
      {
      }
  }
tests: |
  var (from, to) = new Interval(3, 8);
  Assert.Equal(3, from);
  Assert.Equal(8, to);
solution: |
  public class Interval
  {
      public int From { get; }
      public int To { get; }

      public Interval(int from, int to)
      {
          From = from;
          To = to;
      }

      public void Deconstruct(out int from, out int to)
      {
          from = From;
          to = To;
      }
  }
explain: |
  `Deconstruct` должен присвоить все `out`-параметры. Компилятор вызывает его, когда объект стоит справа от деконструкции.
```

::::

::::traps

- **Имена элементов кортежа не влияют на сравнение и совместимость** — во время выполнения их нет.
- **Кортеж — изменяемая структура:** копируется при присваивании, поля можно менять.
- **У анонимного типа `==` сравнивает ссылки**, а `Equals` — значения.
- **`Deconstruct` возвращает `void` и отдаёт значения через `out`**, метод с кортежем в результате не подойдёт.
- **Кортежи плохо подходят для API и сериализации:** в JSON попадут `Item1`, `Item2`.

::::

::::summary

```quiz
id: tuples-recall
type: recall
prompt: Что такое кортеж и как он устроен, как работает деконструкция и чем анонимные типы отличаются от кортежей?
answer: |
  **Кортеж** `(int Min, int Max)` — значение `ValueTuple`: структура с изменяемыми полями `Item1`, `Item2`… Имена элементов — только для компилятора, во время выполнения их нет (поэтому сериализуются как `Item1`). Сравнивается через `==` поэлементно. Удобен, чтобы вернуть несколько значений из метода.
  **Деконструкция** `var (a, b) = value;` разбирает кортеж, запись или объект с методом `void Deconstruct(out ..., out ...)`. Лишнее отбрасывают через `_`. `(a, b) = (b, a)` меняет значения местами.
  **Анонимный тип** `new { Name, Age }` — класс со свойствами только для чтения, без имени, поэтому живёт внутри метода в `var`. `Equals` сравнивает по значению, `==` — по ссылке. Применяется в LINQ-проекциях.
  Если группа значений имеет смысл и передаётся по программе — нужен `record`.
```

::::

::::test

```quiz
id: test-tuple-item
type: output
part: "Кортежи"
prompt: Что выведет код?
code: |
  var t = ("чай", 3, true);
  Console.WriteLine(t.Item2 * 2);
answer: "6"
explain: |
  Элементы кортежа без имён называются `Item1`, `Item2`, `Item3`. Второй элемент — `3`.
```

```quiz
id: test-tuple-is-struct
type: output
part: "Кортежи"
prompt: Что выведет код?
code: |
  var a = (X: 1, Y: 2);
  var b = a;
  b.X = 10;
  Console.WriteLine(a.X);
answer: "1"
explain: |
  Кортеж — структура: `b = a` копирует значение, изменение `b` не затрагивает `a`.
```

```quiz
id: test-tuple-return
type: choice
part: "Кортежи"
prompt: Для чего чаще всего используют кортежи?
options:
  - "Чтобы вернуть из метода несколько значений без out-параметров и отдельного класса"
  - "Чтобы хранить большие наборы данных"
  - "Чтобы объявлять сущности базы данных"
  - "Чтобы описывать контракты сервисов"
answer: 0
explain: |
  Для долгоживущих данных со смыслом лучше записи или классы, а кортеж — лёгкая временная группа.
```

```quiz
id: test-tuple-names-runtime
type: choice
part: "Кортежи"
prompt: Что происходит с именами элементов кортежа `(string Name, int Age)` во время выполнения?
options:
  - "Их нет: тип во время выполнения — ValueTuple<string, int> с полями Item1 и Item2"
  - "Они становятся свойствами отдельного класса"
  - "Они хранятся в каждом значении кортежа"
  - "Их можно получить через ToString"
answer: 0
explain: |
  Имена нужны компилятору, чтобы вы могли писать `person.Name` вместо `person.Item1`.
```

```quiz
id: test-deconstruct-swap
type: output
part: "Деконструкция"
prompt: Что выведет код?
code: |
  var (x, y) = (5, 8);
  (x, y) = (y - x, x);
  Console.WriteLine($"{x} {y}");
answer: "3 5"
explain: |
  Кортеж справа вычисляется из старых значений: `(8 - 5, 5)` = `(3, 5)`, затем раскладывается по переменным.
```

```quiz
id: test-deconstruct-record
type: output
part: "Деконструкция"
prompt: Что выведет код?
code: |
  var (name, _) = new Product("Сыр", 450m);
  Console.WriteLine(name);

  record Product(string Name, decimal Price);
answer: "Сыр"
explain: |
  Позиционная запись получает `Deconstruct` автоматически. Цена отброшена через `_`.
```

```quiz
id: test-deconstruct-method
type: choice
part: "Деконструкция"
prompt: Как должен выглядеть метод, чтобы объект своего класса можно было разобрать как `var (a, b) = obj;`?
options:
  - "public void Deconstruct(out T1 a, out T2 b)"
  - "public (T1, T2) Deconstruct()"
  - "public static void Split(obj, out a, out b)"
  - "public T1 Item1 и public T2 Item2"
answer: 0
explain: |
  Компилятор ищет именно метод `Deconstruct` с `out`-параметрами и результатом `void`.
```

```quiz
id: test-discard
type: choice
part: "Деконструкция"
prompt: Что означает `_` в записи `var (_, age) = person;`?
options:
  - "Отбрасывание: первое значение не нужно и никуда не сохраняется"
  - "Переменную с именем _"
  - "Значение по умолчанию"
  - "Ошибку компиляции"
answer: 0
explain: |
  Отбрасывание показывает, что значение намеренно не используется.
```

```quiz
id: test-anonymous-readonly
type: find-bug
part: "Анонимные типы"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var item = new { Name = "чай", Price = 120 };
  Console.WriteLine(item.Name);
  item.Price = 100;
  Console.WriteLine(item);
answer: 3
explain: |
  Свойства анонимного типа только для чтения.
```

```quiz
id: test-anonymous-tostring
type: output
part: "Анонимные типы"
prompt: Что выведет код?
code: |
  var p = new { X = 1, Y = 2 };
  Console.WriteLine(p);
answer: "{ X = 1, Y = 2 }"
explain: |
  Анонимный тип генерирует `ToString` со всеми свойствами в фигурных скобках.
```

```quiz
id: test-anonymous-where
type: choice
part: "Анонимные типы"
prompt: Почему анонимный объект нельзя удобно вернуть из метода как типизированный результат?
options:
  - "У его типа нет имени, которое можно написать в объявлении метода"
  - "Анонимные объекты удаляются при выходе из метода"
  - "Анонимные типы — структуры"
  - "Анонимные объекты нельзя присваивать переменным"
answer: 0
explain: |
  Поэтому они живут внутри метода в переменных `var`, например в запросах LINQ. Для передачи данных между методами берут записи или кортежи.
```

```quiz
id: test-anonymous-equals
type: output
part: "Анонимные типы"
prompt: Что выведет код?
code: |
  var a = new { Code = "RUB" };
  var b = new { Code = "RUB" };
  Console.WriteLine(a == b);
answer: "False"
explain: |
  У анонимного типа `==` не перегружен и сравнивает ссылки. По значению сравнил бы `a.Equals(b)`.
```

```quiz
id: test-valuetuple-vs-tuple
type: choice
part: "Анонимные типы"
level: middle
prompt: Чем кортеж `(int, string)` отличается от старого System.Tuple<int, string>?
options:
  - "(int, string) — изменяемая структура ValueTuple с поддержкой имён, а Tuple — неизменяемый класс только с Item1 и Item2"
  - "Это одно и то же"
  - "Tuple — структура, а (int, string) — класс"
  - "Tuple поддерживает имена элементов, а ValueTuple — нет"
answer: 0
explain: |
  `ValueTuple` появился в C# 7 вместе с синтаксисом в скобках. Старый `Tuple` в новом коде не используют.
```

::::
