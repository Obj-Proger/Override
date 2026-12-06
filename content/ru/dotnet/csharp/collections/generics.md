---
id: csharp.generics.basics
title: Обобщения (generics)
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 1
requires: [csharp.oop.tuples]
quickCheck: [arraylist-cast, generic-type-safety, generic-inference, default-t]
testMinutes: 6
---

::::warmup

```quiz
id: arraylist-cast
type: choice
prompt: |
  `ArrayList` — старая коллекция, которая хранит элементы как `object`. Что произойдёт при выполнении кода?
code: |
  using System.Collections;

  var list = new ArrayList();
  list.Add(1);
  list.Add("два");
  int sum = 0;
  foreach (object item in list)
      sum += (int)item;
options:
  - "Ошибка во время выполнения на втором элементе"
  - "Ошибка компиляции: в ArrayList нельзя добавить строку"
  - "sum станет равна 1"
  - "Строка «два» будет пропущена"
answer: 0
explain: |
  В `ArrayList` можно положить что угодно, компилятор не проверяет тип. Ошибка обнаружится только при приведении строки к `int` — во время выполнения. С `List<int>` строку не удалось бы даже добавить.
```

::::

::::part Зачем нужны обобщения

Представь, что нужен список чисел, список строк и список пользователей. Писать три одинаковых класса списка, которые отличаются только типом элементов, — плохая идея. Но и один «список чего угодно» тоже плох. Вот как это выглядело в ранних версиях C#: универсальная коллекция `ArrayList` хранила всё как `object`:

```csharp
using System.Collections;  // необобщённые коллекции живут здесь

var list = new ArrayList();
list.Add(42);          // int упаковывается в object
list.Add("текст");     // и строку можно — компилятор не против
int x = (int)list[0];  // нужно приведение и распаковка
int y = (int)list[1];  // исключение во время выполнения
```

Здесь сразу три проблемы:

- **нет проверки типов.** В список чисел можно положить строку, и компилятор промолчит. Ошибка всплывёт только при запуске, в последней строке;
- **приведение при каждом чтении.** Из списка достаётся `object`, и его каждый раз нужно приводить к `int`;
- **упаковка.** Каждое число, положенное в `object`, копируется в кучу (это boxing, отдельная тема). Миллион чисел — миллион лишних объектов.

**Обобщения (generics)** решают все три проблемы. Это классы и методы с **параметром типа**: вместо конкретного типа в коде стоит буква, обычно `T`. Код пишется один раз для «какого-то `T`», а при использовании вместо `T` подставляют нужный тип в угловых скобках:

```csharp
var numbers = new List<int>();
numbers.Add(42);
// numbers.Add("текст");   // ошибка компиляции: ожидается int
int first = numbers[0];  // без приведения и без упаковки
```

`List<int>` читается как «список, у которого `T` — это `int`». Он хранит именно `int`:

- положить туда строку не даст компилятор;
- при чтении приведение не нужно: `numbers[0]` уже `int`;
- числа лежат как есть, без упаковки.

Поэтому `ArrayList` и другие необобщённые коллекции в новом коде не используют.

```quiz
id: generic-type-safety
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var names = new List<string>();
  names.Add("Анна");
  names.Add(42);
  Console.WriteLine(names.Count);
answer: 3
explain: |
  `List<string>` принимает только строки. Число отклоняется ещё при компиляции — в этом и смысл обобщений.
variants:
  - code: |
      var prices = new List<decimal>();
      prices.Add(10m);
      string first = prices[0];
      Console.WriteLine(first);
    answer: 3
    explain: |
      Элемент `List<decimal>` имеет тип `decimal`, неявно в строку он не превращается. Нужно `prices[0].ToString()`.
```

::::

::::part Обобщённые методы и классы

Свои обобщённые методы и классы пишут так же: параметр типа ставят в угловых скобках после имени. Обычно его называют `T`, а если параметров несколько — `T` с пояснением: `TKey`, `TValue`, `TResult`.

### Обобщённый метод

Метод `Swap` меняет местами значения двух переменных. Он одинаково работает для чисел, строк и чего угодно ещё, поэтому вместо конкретного типа в нём стоит `T`:

```csharp
static void Swap<T>(ref T a, ref T b)
{
    T temp = a;
    a = b;
    b = temp;
}

int x = 1, y = 2;
Swap<int>(ref x, ref y);  // явно
Swap(ref x, ref y);       // T выведен из аргументов: int

string s1 = "a", s2 = "b";
Swap(ref s1, ref s2);  // тот же метод, T = string
```

Обычно `<int>` можно не писать: компилятор сам **выводит** `T` из аргументов. Видит, что переданы переменные `int`, — значит, `T` это `int`. Но если `T` встречается только в результате метода (например, `T Create<T>()`), выводить не из чего, и тип указывают явно: `Create<int>()`.

### Обобщённый класс

```csharp
var box = new Box<int>(5);           // Value имеет тип int
var named = new Box<string>("кот");  // Value имеет тип string

public class Box<T>
{
    public T Value { get; }
    public Box(T value) => Value = value;
}

public class Pair<TFirst, TSecond>  // параметров может быть несколько
{
    public TFirst First { get; init; } = default!;
    public TSecond Second { get; init; } = default!;
}
```

### default(T)

Внутри обобщённого кода неизвестно, что такое `T`. Как тогда вернуть «пустое» значение? `0` не подойдёт для строк, `null` — для чисел. Для этого есть **`default(T)`** — значение по умолчанию для любого `T`: `0` для чисел, `false` для `bool`, `null` для ссылочных типов. Если тип понятен из контекста, пишут короче — просто `default`:

```csharp
static T FirstOrDefault<T>(T[] items) => items.Length > 0 ? items[0] : default!;
```

Обобщёнными бывают и интерфейсы (`IEquatable<T>`, `IComparable<T>`) и записи (`record Result<T>(T Value, bool Ok);`).

```quiz
id: generic-inference
type: output
prompt: Что выведет код?
code: |
  Console.WriteLine(Describe(42));
  Console.WriteLine(Describe("кот"));

  string Describe<T>(T value) => $"{typeof(T).Name}: {value}";
answer: |
  Int32: 42
  String: кот
explain: |
  `T` выводится из аргумента: для `42` — `int` (его имя в .NET — `Int32`), для `"кот"` — `string`. `typeof(T)` даёт тип, подставленный вместо параметра.
```

```quiz
id: default-t
type: output
prompt: Что выведет код?
code: |
  Console.WriteLine(Empty<int>());
  Console.WriteLine(Empty<bool>());

  T Empty<T>() => default!;
answer: |
  0
  False
explain: |
  `default` для `int` — `0`, для `bool` — `false`. Тип указан явно, потому что вывести его не из чего: аргументов нет.
variants:
  - code: |
      Console.WriteLine(Empty<string>() is null);
      Console.WriteLine(Empty<double>());

      T Empty<T>() => default!;
    answer: |
      True
      0
    explain: |
      Для ссылочного типа `default` — `null`, для `double` — `0`.
```

::::

::::part Как обобщения работают в .NET

В .NET обобщения **существуют и во время работы программы**: `List<int>` и `List<string>` — два разных типа, и .NET знает, что подставлено вместо `T`. Поэтому:

- `typeof(List<int>) == typeof(List<string>)` — `false`;
- проверка `obj is List<int>` работает.

Как это устроено внутри. Программу при запуске переводит в машинный код JIT-компилятор. С обобщениями он поступает так:

- для **каждого значимого типа** он делает **отдельную** копию кода. `List<int>` и `List<double>` получают свой код, и элементы в них лежат как настоящие `int` и `double`, без упаковки;
- для **всех ссылочных типов** код **один на всех**. Ссылка на любой объект занимает в памяти одинаково, поэтому `List<string>` и `List<User>` могут выполнять одни и те же инструкции.

Важное следствие: **у каждого подставленного типа свои статические поля**. `Counter<int>` и `Counter<string>` — разные типы, и статическое поле у них разное:

```csharp
Counter<int>.Count++;
Counter<int>.Count++;
Counter<string>.Count++;

Console.WriteLine(Counter<int>.Count);     // 2
Console.WriteLine(Counter<string>.Count);  // 1

static class Counter<T>
{
    public static int Count;
}
```

Для сравнения: в Java обобщения **стираются** при компиляции. Во время работы программы `List<Integer>` и `List<String>` там — один и тот же тип, а число в коллекцию не положить без обёртки-объекта. В C# такой проблемы нет.

```quiz
id: generic-static
type: output
prompt: Что выведет код?
code: |
  Registry<int>.Items++;
  Registry<string>.Items++;
  Registry<int>.Items++;
  Console.WriteLine(Registry<int>.Items + " " + Registry<string>.Items);

  static class Registry<T>
  {
      public static int Items;
  }
answer: "2 1"
explain: |
  `Registry<int>` и `Registry<string>` — разные типы, у каждого своё статическое поле.
```

:::level middle

**Открытые и закрытые типы.** `List<>` без подставленного типа называется открытым обобщённым типом (`typeof(List<>)`), объект такого типа создать нельзя. `List<int>`, где тип подставлен, — закрытый. Через рефлексию можно закрыть тип во время работы: `typeof(List<>).MakeGenericType(typeof(int))`.

**Кэш на статическом поле.** Раз у каждого `T` своё статическое поле, обобщённый статический класс — дешёвый кэш по типу: `static class Cache<T> { public static readonly string Name = typeof(T).Name; }`. Значение вычисляется один раз для каждого `T` и дальше читается без словаря. Так устроен, например, `EqualityComparer<T>.Default`.

**Общий код для ссылочных типов.** Код `List<string>` и `List<User>` один, но иногда ему нужно знать настоящий `T` (например, для `typeof(T)`). Он получает его через скрытый параметр — таблицу с информацией о типах. Это небольшая цена за то, что не нужно хранить отдельную копию машинного кода для каждого класса.

```quiz
id: generic-jit-sharing
type: choice
level: middle
prompt: Для каких аргументов типа JIT создаёт отдельную версию машинного кода обобщённого метода?
options:
  - "Для каждого значимого типа отдельно, а для всех ссылочных — одну общую"
  - "Для каждого типа отдельно, включая ссылочные"
  - "Одну версию для всех типов"
  - "Только для string"
answer: 0
explain: |
  Значимые типы разного размера и требуют своего кода без упаковки. Все ссылки одного размера, поэтому код для них общий.
```

:::

::::

::::practice

```quiz
id: swap-task
type: code
lang: csharp
prompt: |
  Допишите обобщённый метод `Swap`: он меняет местами элементы массива с индексами `i` и `j`. Метод должен работать с массивом любого типа.
starter: |
  public static class ArrayTools
  {
      public static void Swap<T>(T[] items, int i, int j)
      {
      }
  }
tests: |
  var numbers = new[] { 1, 2, 3 };
  ArrayTools.Swap(numbers, 0, 2);
  Assert.Equal(new[] { 3, 2, 1 }, numbers);
  var words = new[] { "a", "b" };
  ArrayTools.Swap(words, 0, 1);
  Assert.Equal(new[] { "b", "a" }, words);
solution: |
  public static class ArrayTools
  {
      public static void Swap<T>(T[] items, int i, int j)
      {
          T temp = items[i];
          items[i] = items[j];
          items[j] = temp;
      }
  }
explain: |
  Один метод работает и с `int[]`, и с `string[]`: вместо `T` подставляется тип элементов, и временная переменная имеет тот же тип.
variants:
  - prompt: |
      Допишите обобщённый метод `Repeat`: он возвращает массив длины `count`, где каждый элемент равен `value`. Метод должен работать с любым типом.
    starter: |
      public static class ArrayTools
      {
          public static T[] Repeat<T>(T value, int count)
          {
          }
      }
    tests: |
      Assert.Equal(new[] { 7, 7, 7 }, ArrayTools.Repeat(7, 3));
      Assert.Equal(new[] { "ок", "ок" }, ArrayTools.Repeat("ок", 2));
      Assert.Equal(0, ArrayTools.Repeat(1.5, 0).Length);
    solution: |
      public static class ArrayTools
      {
          public static T[] Repeat<T>(T value, int count)
          {
              var result = new T[count];
              for (int i = 0; i < count; i++)
                  result[i] = value;
              return result;
          }
      }
    explain: |
      Массив `new T[count]` создаётся для подставленного типа. `T` выводится из аргумента `value`.
```

```quiz
id: slot-task
type: code
lang: csharp
prompt: |
  Допишите обобщённый класс `Slot<T>` — ячейку для одного значения. `Put` кладёт значение, `HasValue` показывает, занята ли ячейка. `Take` возвращает значение и освобождает ячейку, а для пустой ячейки возвращает `default`.
starter: |
  public class Slot<T>
  {
      private T _value = default!;

      public bool HasValue { get; private set; }

      public void Put(T value)
      {
      }

      public T Take()
      {
      }
  }
tests: |
  var slot = new Slot<int>();
  Assert.False(slot.HasValue);
  slot.Put(5);
  Assert.True(slot.HasValue);
  Assert.Equal(5, slot.Take());
  Assert.False(slot.HasValue);
  Assert.Equal(0, slot.Take());
  var text = new Slot<string>();
  Assert.Null(text.Take());
  text.Put("кот");
  Assert.Equal("кот", text.Take());
solution: |
  public class Slot<T>
  {
      private T _value = default!;

      public bool HasValue { get; private set; }

      public void Put(T value)
      {
          _value = value;
          HasValue = true;
      }

      public T Take()
      {
          T result = _value;
          _value = default!;
          HasValue = false;
          return result;
      }
  }
explain: |
  Класс написан один раз и работает с любым `T`. `default` даёт 0 для `int` и `null` для `string`, поэтому пустая ячейка возвращает «ничего» для любого типа.
```

::::

::::traps

- **Необобщённые коллекции (`ArrayList`, `Hashtable`) не используют:** нет проверки типов и есть упаковка.
- **Статическое поле обобщённого типа своё у каждого `T`:** `Counter<int>.Count` и `Counter<string>.Count` — разные поля.
- **`T` выводится только из аргументов**, не из типа результата: `Empty<int>()` без `<int>` не скомпилируется.
- **`default(T)` для ссылочного типа — `null`**, для чисел — `0`, для `bool` — `false`.
- **`List<int>` и `List<string>` — разные типы во время выполнения**, обобщения в .NET не стираются.

::::

::::summary

```quiz
id: generics-recall
type: recall
prompt: Зачем нужны обобщения, как объявить обобщённый метод и класс и как обобщения устроены в .NET во время выполнения?
answer: |
  **Обобщения** — типы и методы с параметром типа `T`, который заменяется конкретным типом при использовании. Они дают проверку типов при компиляции, убирают приведения и упаковку значимых типов — в отличие от старых коллекций на `object` вроде `ArrayList`.
  **Объявление**: метод `void Swap<T>(ref T a, ref T b)`, класс `class Box<T>`, несколько параметров `Pair<TFirst, TSecond>`. `T` у метода обычно выводится из аргументов. `default(T)` — значение по умолчанию: 0, `false` или `null`.
  **Во время выполнения** обобщения сохраняются: `List<int>` и `List<string>` — разные типы. Для каждого значимого типа JIT генерирует свой код без упаковки, для ссылочных — общий. Статические поля свои у каждого закрытого типа, на этом строят кэши по типу. В Java, для сравнения, обобщения стираются.
```

::::

::::test

```quiz
id: test-generics-benefits
type: multi
part: "Зачем нужны обобщения"
prompt: Что дают обобщённые коллекции по сравнению с коллекциями на object вроде ArrayList?
options:
  - "Проверку типов при компиляции"
  - "Отсутствие приведений при чтении"
  - "Отсутствие упаковки значимых типов"
  - "Возможность хранить элементы разных типов в одной коллекции"
answer: [0, 1, 2]
explain: |
  Хранить что угодно позволяет как раз `ArrayList`, и это его недостаток, а не преимущество обобщений.
```

```quiz
id: test-arraylist-boxing
type: choice
part: "Зачем нужны обобщения"
prompt: Что происходит при `arrayList.Add(5)` для старой коллекции ArrayList?
options:
  - "Число упаковывается в object"
  - "Число хранится как int без упаковки"
  - "Ошибка компиляции"
  - "Число превращается в строку"
answer: 0
explain: |
  `ArrayList` хранит элементы как `object`, поэтому каждое значение значимого типа упаковывается.
```

```quiz
id: test-list-int-add-string
type: find-bug
part: "Зачем нужны обобщения"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var ages = new List<int> { 25, 30 };
  int total = ages[0] + ages[1];
  ages.Add("35");
  Console.WriteLine(total);
answer: 3
explain: |
  В `List<int>` можно добавить только `int`. Строка `"35"` не превращается в число автоматически.
```

```quiz
id: test-generic-method-call
type: output
part: "Обобщённые методы и классы"
prompt: Что выведет код?
code: |
  var box = new Box<string>("кот");
  Console.WriteLine(box.Value.Length);

  class Box<T>
  {
      public T Value { get; }
      public Box(T value) => Value = value;
  }
answer: "3"
explain: |
  В `Box<string>` свойство `Value` имеет тип `string`, поэтому у него есть `Length` без приведения.
```

```quiz
id: test-explicit-type-arg
type: find-bug
part: "Обобщённые методы и классы"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var a = Create<int>();
  var b = Create();
  Console.WriteLine(a + b);

  T Create<T>() => default!;
answer: 2
explain: |
  `T` выводится из аргументов, а у `Create` их нет. Тип нужно указать явно: `Create<int>()`.
```

```quiz
id: test-default-ref
type: output
part: "Обобщённые методы и классы"
prompt: Что выведет код?
code: |
  Console.WriteLine(Pick(new string[0]) ?? "пусто");

  T Pick<T>(T[] items) => items.Length > 0 ? items[0] : default!;
answer: "пусто"
explain: |
  Массив пустой, метод вернул `default` для `string` — `null`, и `??` подставил «пусто».
```

```quiz
id: test-type-param-naming
type: choice
part: "Обобщённые методы и классы"
prompt: Как по соглашению называют параметры типа в обобщённом словаре?
options:
  - "TKey и TValue"
  - "Key и Value"
  - "K и V"
  - "KeyType и ValueType"
answer: 0
explain: |
  Параметры типа называют `T` или `T` с пояснением: `TKey`, `TValue`, `TResult`.
```

```quiz
id: test-generic-runtime-types
type: output
part: "Как обобщения работают в .NET"
prompt: Что выведет код?
code: |
  Console.WriteLine(typeof(List<int>) == typeof(List<string>));
answer: "False"
explain: |
  В .NET обобщения не стираются: `List<int>` и `List<string>` — разные типы во время выполнения.
```

```quiz
id: test-generic-static-field
type: output
part: "Как обобщения работают в .NET"
prompt: Что выведет код?
code: |
  Tracker<int>.Calls = 5;
  Tracker<long>.Calls = 7;
  Console.WriteLine(Tracker<int>.Calls);

  static class Tracker<T>
  {
      public static int Calls;
  }
answer: "5"
explain: |
  У `Tracker<int>` и `Tracker<long>` разные статические поля, присваивание второму первое не меняет.
```

```quiz
id: test-value-type-no-boxing
type: choice
part: "Как обобщения работают в .NET"
prompt: Почему элементы List<int> хранятся без упаковки?
options:
  - "Для List<int> JIT создаёт отдельную версию кода, где элементы лежат в массиве int[]"
  - "List<int> превращает числа в строки"
  - "Упаковка происходит, но её не видно"
  - "List<int> хранит ссылки на int"
answer: 0
explain: |
  Для каждого значимого типа обобщённый код компилируется отдельно, со знанием настоящего типа элементов.
```

```quiz
id: test-java-erasure
type: choice
part: "Как обобщения работают в .NET"
prompt: Чем обобщения .NET отличаются от обобщений Java?
options:
  - "В .NET параметры типа сохраняются во время выполнения, а в Java стираются"
  - "В Java параметры типа сохраняются, а в .NET стираются"
  - "Ничем, устроены одинаково"
  - "В .NET нет обобщённых методов"
answer: 0
explain: |
  Поэтому в C# работают `typeof(T)`, `obj is List<int>` и коллекции значимых типов без обёрток.
```

```quiz
id: test-open-generic
type: choice
part: "Как обобщения работают в .NET"
level: middle
prompt: Что такое typeof(List<>)?
options:
  - "Открытый обобщённый тип: объект такого типа создать нельзя, но из него можно получить закрытый тип"
  - "Ошибка компиляции"
  - "То же, что typeof(List<object>)"
  - "Тип пустого списка"
answer: 0
explain: |
  Закрытый тип получают через `MakeGenericType(typeof(int))` — так делают контейнеры зависимостей и библиотеки на рефлексии.
```

::::
