---
id: csharp.generics.constraints
title: Ограничения обобщений и вариантность
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 2
requires: [csharp.generics.basics]
quickCheck: [compareto-without-constraint, new-constraint, list-variance, array-covariance]
testMinutes: 6
---

::::warmup

```quiz
id: compareto-without-constraint
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  Console.WriteLine(Max(3, 7));

  T Max<T>(T a, T b)
  {
      return a.CompareTo(b) > 0 ? a : b;
  }
answer: [3, 5]
explain: |
  Про произвольный `T` компилятор знает только то, что это `object`, а у `object` нет `CompareTo`. Нужно ограничение `where T : IComparable<T>` — тогда метод можно вызывать только с типами, которые умеют сравниваться.
variants:
  - code: |
      Console.WriteLine(Total(new[] { 1, 2, 3 }));

      int Total<T>(T[] items)
      {
          int sum = 0;
          foreach (var item in items)
              sum += item.Length;
          return sum;
      }
    answer: 7
    explain: |
      У произвольного `T` нет свойства `Length`. Компилятор разрешает только члены `object` или те, что гарантирует ограничение `where`.
```

::::

::::part Зачем нужны ограничения

Внутри обобщённого кода `T` может оказаться чем угодно, поэтому компилятор разрешает только то, что есть у любого типа: члены `object` — `Equals`, `GetHashCode`, `ToString`. Чтобы пользоваться чем-то ещё, параметр **ограничивают** через `where`:

```csharp
static T Max<T>(T a, T b) where T : IComparable<T>
{
    return a.CompareTo(b) > 0 ? a : b;  // теперь CompareTo доступен
}

Console.WriteLine(Max(3, 7));          // 7
Console.WriteLine(Max("кот", "дом"));  // кот: строки сравниваются по алфавиту
// Max(new object(), new object());    // ошибка: object не реализует IComparable<object>
```

Ограничение работает в обе стороны:

- **внутри метода** можно вызывать члены из ограничения;
- **при вызове** компилятор проверяет, что подставленный тип ограничению удовлетворяет.

`IComparable<T>` — стандартный интерфейс с методом `CompareTo`: отрицательное число, если объект меньше аргумента, `0` — если равен, положительное — если больше. Его реализуют числа, строки, `DateTime` и многие другие типы; можно реализовать и в своём.

```quiz
id: constraint-call-check
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var a = Max(2, 5);
  var b = Max(new User(), new User());
  Console.WriteLine(a);

  T Max<T>(T x, T y) where T : IComparable<T> => x.CompareTo(y) > 0 ? x : y;

  class User { }
answer: [2, 7]
explain: |
  `User` не реализует `IComparable<User>`, поэтому не подходит под ограничение. Компилятор отклоняет такой вызов.
```

::::

::::part Виды ограничений

| Ограничение | Что требует |
|---|---|
| `where T : class` | ссылочный тип |
| `where T : struct` | значимый тип, не допускающий `null` |
| `where T : new()` | открытый конструктор без параметров — можно писать `new T()` |
| `where T : BaseClass` | `BaseClass` или наследник |
| `where T : IInterface` | реализует интерфейс |
| `where T : notnull` | тип, не допускающий `null` |
| `where T : unmanaged` | значимый тип без ссылок внутри (числа, структуры из чисел) |

Ограничения сочетаются через запятую, а для нескольких параметров пишут несколько `where`:

```csharp
class Repository<TEntity, TKey>
    where TEntity : class, IEntity<TKey>, new()  // ссылочный, с Id, создаётся через new()
    where TKey : notnull
{
    public TEntity CreateEmpty() => new TEntity();
}
```

Порядок важен: сначала `class`, `struct` или базовый класс, потом интерфейсы, `new()` — последним. `struct` и `new()` вместе не пишут: у структуры конструктор без параметров есть всегда.

```csharp
static List<T> CreateMany<T>(int count) where T : new()
{
    var result = new List<T>();
    for (int i = 0; i < count; i++)
        result.Add(new T());  // без new() так написать нельзя
    return result;
}
```

Ограничение `class` разрешает присвоить переменной типа `T` значение `null`, а `struct` — писать `T?` в смысле `Nullable<T>`.

```quiz
id: new-constraint
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var items = Fill<Item>(3);
  Console.WriteLine(items.Count);

  List<T> Fill<T>(int count)
  {
      var list = new List<T>();
      for (int i = 0; i < count; i++)
          list.Add(new T());
      return list;
  }

  class Item { }
answer: [4, 8]
explain: |
  `new T()` можно писать, только если у `T` есть ограничение `new()`: иначе компилятор не знает, есть ли у типа конструктор без параметров. Ошибка возникает в строке 8, а исправление — `where T : new()` в объявлении, строка 4. Засчитываются обе.
```

::::

::::part Вариантность: in и out

Можно ли использовать `List<string>` там, где ждут `List<object>`? Строка — это `object`, но **нет**:

```csharp
List<string> words = new() { "кот" };
// List<object> objects = words;  // ошибка компиляции
// objects.Add(42);               // если бы было можно — число попало бы в список строк
```

Обобщённые типы по умолчанию **инвариантны**: `List<string>` и `List<object>` никак не связаны.

Но если тип **только отдаёт** `T` наружу, подмена безопасна. Такие интерфейсы помечают параметр **`out`** — это **ковариантность**:

```csharp
IEnumerable<string> words = new List<string> { "кот" };
IEnumerable<object> objects = words;  // можно: IEnumerable<out T> только отдаёт элементы
```

Через `IEnumerable<T>` элементы можно только читать, добавить число в список строк не получится — поэтому присваивание разрешено.

Обратный случай — тип **только принимает** `T`. Параметр помечают **`in`** — **контравариантность**:

```csharp
IComparer<object> byText = new ByText();
IComparer<string> forStrings = byText;  // можно: кто сравнивает любые object, сравнит и строки

class ByText : IComparer<object>
{
    public int Compare(object? a, object? b) => string.Compare(a?.ToString(), b?.ToString());
}
```

| | Направление | Пример |
|---|---|---|
| `out T` (ковариантность) | `I<Derived>` → `I<Base>` | `IEnumerable<out T>`, `IReadOnlyList<out T>` |
| `in T` (контравариантность) | `I<Base>` → `I<Derived>` | `IComparer<in T>`, `IEqualityComparer<in T>` |
| без пометки (инвариантность) | никак | `List<T>`, `IList<T>`, `Dictionary<TKey, TValue>` |

![Вариантность](variance.svg "Подмена безопасна, когда T только выходит наружу (out) или только входит (in)")

Ограничения вариантности: она бывает только у **интерфейсов и делегатов** (не у классов) и работает только для **ссылочных** типов: `IEnumerable<int>` к `IEnumerable<object>` не приводится.

**Массивы ковариантны — и это небезопасно.** Исторически `string[]` можно присвоить `object[]`. Проверка переносится на время выполнения:

```csharp
object[] items = new string[2];
items[0] = "ок";  // нормально
items[1] = 42;    // ArrayTypeMismatchException во время выполнения
```

```quiz
id: list-variance
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var cats = new List<string> { "Мурка" };
  IEnumerable<object> all = cats;
  List<object> list = cats;
  Console.WriteLine(list.Count);
answer: 3
explain: |
  `IEnumerable<out T>` ковариантен, поэтому строка 2 в порядке. `List<T>` инвариантен: через `List<object>` можно было бы добавить в список строк число.
variants:
  - code: |
      var numbers = new List<int> { 1, 2 };
      IEnumerable<int> view = numbers;
      IEnumerable<object> boxed = numbers;
      Console.WriteLine(boxed.Count());
    answer: 3
    explain: |
      Вариантность работает только для ссылочных типов. `int` — значимый, его элементы пришлось бы упаковать, поэтому `IEnumerable<int>` к `IEnumerable<object>` не приводится.
```

```quiz
id: array-covariance
type: choice
prompt: Что произойдёт при выполнении кода?
code: |
  object[] items = new string[3];
  items[0] = "текст";
  items[1] = 5;
options:
  - "Исключение во время выполнения при записи числа"
  - "Ошибка компиляции в первой строке"
  - "Число превратится в строку «5»"
  - "Код выполнится без ошибок"
answer: 0
explain: |
  Массивы ковариантны: `string[]` можно присвоить `object[]`. Компилятор пропустит запись числа, но настоящий массив — строковый, и среда бросит `ArrayTypeMismatchException`.
```

:::level middle

**Почему `out` и `in` безопасны.** Параметр с `out` может стоять только в позиции результата: методы возвращают `T`, но не принимают его. Тогда `I<Cat>` можно выдать за `I<Animal>` — читающий получит кошку там, где ждал животное, и это верно. С `in` — наоборот: `T` только в параметрах, и объект, принимающий любых животных, справится с кошкой. Компилятор проверяет эти позиции при объявлении интерфейса.

**Обобщённая математика.** С C# 11 ограничение может требовать статических членов: `where T : INumber<T>` даёт `T.Zero`, операторы `+`, `*` и сравнение. Так пишется один `Sum<T>` для `int`, `double` и `decimal`:

```csharp
using System.Numerics;  // здесь объявлен INumber<T>

static T Sum<T>(T[] items) where T : INumber<T>
{
    T total = T.Zero;
    foreach (var item in items)
        total += item;
    return total;
}
```

Раньше для этого приходилось писать отдельную перегрузку на каждый числовой тип.

```quiz
id: inumber-sum
type: choice
level: middle
prompt: |
  Что даёт ограничение `where T : INumber<T>`?
options:
  - "Возможность использовать операторы вроде + и значения T.Zero для любого числового T"
  - "Запрещает передавать числа"
  - "Превращает T в double"
  - "Позволяет T быть null"
answer: 0
explain: |
  `INumber<T>` объявляет статические абстрактные члены — операторы и константы, — и обобщённый код может считать над любым числовым типом.
```

:::

::::

::::practice

```quiz
id: max-task
type: code
lang: csharp
prompt: |
  Допишите обобщённый метод `MaxOf`: он возвращает наибольший элемент непустого массива. Метод должен работать с любым типом, который умеет сравниваться, — добавьте нужное ограничение и используйте `CompareTo`.
starter: |
  public static class Finder
  {
      public static T MaxOf<T>(T[] items)
      {
      }
  }
tests: |
  Assert.Equal(9, Finder.MaxOf(new[] { 3, 9, 1 }));
  Assert.Equal("яблоко", Finder.MaxOf(new[] { "груша", "яблоко", "арбуз" }));
  Assert.Equal(2.5, Finder.MaxOf(new[] { 2.5 }));
solution: |
  public static class Finder
  {
      public static T MaxOf<T>(T[] items) where T : IComparable<T>
      {
          T max = items[0];
          foreach (var item in items)
              if (item.CompareTo(max) > 0)
                  max = item;
          return max;
      }
  }
explain: |
  Ограничение `IComparable<T>` разрешает вызывать `CompareTo` и одновременно не даёт вызвать метод с типом, который сравниваться не умеет.
variants:
  - prompt: |
      Допишите обобщённый метод `Clamp`: он возвращает `value`, если оно между `min` и `max`, иначе ближайшую из границ. Метод должен работать с любым типом, который умеет сравниваться, — добавьте нужное ограничение и используйте `CompareTo`.
    starter: |
      public static class Finder
      {
          public static T Clamp<T>(T value, T min, T max)
          {
          }
      }
    tests: |
      Assert.Equal(5, Finder.Clamp(5, 1, 10));
      Assert.Equal(1, Finder.Clamp(-3, 1, 10));
      Assert.Equal(10, Finder.Clamp(42, 1, 10));
      Assert.Equal("в", Finder.Clamp("я", "а", "в"));
    solution: |
      public static class Finder
      {
          public static T Clamp<T>(T value, T min, T max) where T : IComparable<T>
          {
              if (value.CompareTo(min) < 0)
                  return min;
              if (value.CompareTo(max) > 0)
                  return max;
              return value;
          }
      }
    explain: |
      `CompareTo` возвращает отрицательное число, если объект меньше аргумента, и положительное — если больше. Ограничение делает метод доступным для любых сравнимых типов.
```

```quiz
id: create-many-task
type: code
lang: csharp
prompt: |
  Допишите обобщённый метод `CreateMany`: он возвращает список из `count` новых объектов типа `T`, созданных конструктором без параметров. Добавьте нужное ограничение.
starter: |
  public static class Factory
  {
      public static List<T> CreateMany<T>(int count)
      {
      }
  }

  public class Order
  {
      public string Status { get; set; } = "Новый";
  }
tests: |
  var orders = Factory.CreateMany<Order>(3);
  Assert.Equal(3, orders.Count);
  Assert.Equal("Новый", orders[2].Status);
  Assert.False(ReferenceEquals(orders[0], orders[1]));
  Assert.Equal(0, Factory.CreateMany<Order>(0).Count);
solution: |
  public static class Factory
  {
      public static List<T> CreateMany<T>(int count) where T : new()
      {
          var result = new List<T>();
          for (int i = 0; i < count; i++)
              result.Add(new T());
          return result;
      }
  }

  public class Order
  {
      public string Status { get; set; } = "Новый";
  }
explain: |
  Ограничение `new()` разрешает писать `new T()`. Каждый вызов создаёт отдельный объект.
```

::::

::::traps

- **Без ограничения у `T` доступны только члены `object`.**
- **`new T()` требует ограничения `new()`**, и оно пишется последним.
- **`List<string>` нельзя присвоить `List<object>`:** `List<T>` инвариантен. Можно — `IEnumerable<object>`.
- **Вариантность только у интерфейсов и делегатов и только для ссылочных типов.**
- **Массивы ковариантны небезопасно:** запись неверного типа бросит `ArrayTypeMismatchException`.

::::

::::summary

```quiz
id: constraints-recall
type: recall
prompt: Зачем нужны ограничения where и какие они бывают? Что такое ковариантность и контравариантность в C#?
answer: |
  **Ограничения** сообщают компилятору, что умеет `T`: внутри можно вызывать члены ограничения, а при вызове компилятор проверяет подставленный тип. Виды: `class`, `struct`, `new()` (можно `new T()`), базовый класс, интерфейс (например `IComparable<T>` для `CompareTo`), `notnull`, `unmanaged`. Сначала `class`/`struct`/базовый класс, потом интерфейсы, `new()` последним.
  **Вариантность**: обобщённые типы по умолчанию инвариантны (`List<string>` не `List<object>`). **Ковариантность** `out T` — тип только отдаёт `T`, можно `IEnumerable<string>` → `IEnumerable<object>`. **Контравариантность** `in T` — тип только принимает `T`, можно `IComparer<object>` → `IComparer<string>`. Бывает только у интерфейсов и делегатов и только для ссылочных типов.
  Массивы ковариантны небезопасно: `object[] a = new string[1]; a[0] = 1;` бросит `ArrayTypeMismatchException`.
```

::::

::::test

```quiz
id: test-unconstrained-members
type: choice
part: "Зачем нужны ограничения"
prompt: Какие члены доступны у значения типа T без ограничений?
options:
  - "Только члены object: Equals, GetHashCode, ToString"
  - "Любые члены подставленного типа"
  - "Никакие"
  - "Только операторы + и -"
answer: 0
explain: |
  Компилятор проверяет обобщённый код один раз для всех возможных `T`, поэтому разрешает только то, что есть у любого типа.
```

```quiz
id: test-icomparable-meaning
type: output
part: "Зачем нужны ограничения"
prompt: Что выведет код?
code: |
  Console.WriteLine(5.CompareTo(3) > 0);
  Console.WriteLine("а".CompareTo("б") < 0);
answer: |
  True
  True
explain: |
  `CompareTo` возвращает положительное число, если объект больше аргумента, и отрицательное — если меньше. 5 больше 3, «а» раньше «б» по алфавиту.
```

```quiz
id: test-constraint-checked-at-call
type: choice
part: "Зачем нужны ограничения"
prompt: |
  Что делает компилятор, если вызвать метод с `where T : IComparable<T>` и типом, который не реализует этот интерфейс?
options:
  - "Выдаёт ошибку компиляции в месте вызова"
  - "Бросает исключение во время выполнения"
  - "Вызывает метод, но CompareTo вернёт 0"
  - "Молча приводит тип к object"
answer: 0
explain: |
  Ограничение проверяется при компиляции, до запуска программы.
```

```quiz
id: test-constraint-kinds
type: choice
part: "Виды ограничений"
prompt: Какое ограничение позволяет написать `new T()` в обобщённом методе?
options:
  - "where T : new()"
  - "where T : class"
  - "where T : notnull"
  - "where T : object"
answer: 0
explain: |
  `new()` требует открытый конструктор без параметров.
```

```quiz
id: test-constraint-order
type: find-bug
part: "Виды ограничений"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var service = new Cache<Product>();
  Console.WriteLine(service.Count);

  class Cache<T> where T : new(), class
  {
      public int Count => 0;
  }

  class Product { }
answer: 4
explain: |
  Ограничение `new()` должно стоять последним: `where T : class, new()`.
```

```quiz
id: test-class-constraint
type: choice
part: "Виды ограничений"
prompt: |
  Что требует ограничение `where T : struct`?
options:
  - "T должен быть значимым типом, не допускающим null"
  - "T должен быть структурой, объявленной в этом же файле"
  - "T должен быть ссылочным типом"
  - "T должен иметь конструктор с параметрами"
answer: 0
explain: |
  Подойдут `int`, `DateTime`, свои структуры, но не `int?` и не классы.
```

```quiz
id: test-base-class-constraint
type: output
part: "Виды ограничений"
prompt: Что выведет код?
code: |
  Console.WriteLine(Area(new Square { Side = 3 }));

  double Area<T>(T shape) where T : Shape => shape.Area();

  abstract class Shape { public abstract double Area(); }
  class Square : Shape
  {
      public double Side { get; init; }
      public override double Area() => Side * Side;
  }
answer: "9"
explain: |
  Ограничение базовым классом даёт доступ к его членам, а вызов виртуальный — выполнится версия `Square`.
```

```quiz
id: test-covariance-ienumerable
type: choice
part: "Вариантность: in и out"
prompt: Почему `IEnumerable<string>` можно присвоить переменной `IEnumerable<object>`, а `List<string>` переменной `List<object>` — нельзя?
options:
  - "IEnumerable<out T> только отдаёт элементы, а через List<object> можно было бы добавить в список строк не-строку"
  - "List<T> — класс, а классы нельзя присваивать"
  - "IEnumerable работает только со строками"
  - "Это ограничение старых версий C#, сейчас можно оба"
answer: 0
explain: |
  Ковариантность безопасна, только когда `T` идёт наружу. `List<T>` и принимает, и отдаёт `T`, поэтому инвариантен.
```

```quiz
id: test-contravariance
type: choice
part: "Вариантность: in и out"
prompt: Какое присваивание разрешено благодаря контравариантности `IComparer<in T>`?
options:
  - "IComparer<string> c = comparerOfObject;"
  - "IComparer<object> c = comparerOfString;"
  - "IComparer<int> c = comparerOfObject;"
  - "List<string> c = comparerOfString;"
answer: 0
explain: |
  Кто умеет сравнивать любые объекты, сравнит и строки. Для `int` не подходит: вариантность работает только со ссылочными типами.
```

```quiz
id: test-variance-where
type: multi
part: "Вариантность: in и out"
prompt: Где в C# возможна вариантность параметров типа (in и out)?
options:
  - "У обобщённых интерфейсов"
  - "У обобщённых делегатов"
  - "У обобщённых классов"
  - "У обобщённых структур"
answer: [0, 1]
explain: |
  Классы и структуры всегда инвариантны: `List<T>` нельзя сделать ковариантным.
```

```quiz
id: test-array-covariance-runtime
type: choice
part: "Вариантность: in и out"
prompt: Почему ковариантность массивов называют небезопасной?
options:
  - "Ошибка записи элемента неверного типа обнаруживается только во время выполнения"
  - "Массивы теряют элементы при присваивании"
  - "Компилятор запрещает присваивать string[] переменной object[]"
  - "Массивы копируются при каждом присваивании"
answer: 0
explain: |
  `object[] a = new string[1]; a[0] = 1;` компилируется, но бросает `ArrayTypeMismatchException`.
```

```quiz
id: test-out-position
type: choice
part: "Вариантность: in и out"
level: middle
prompt: |
  В интерфейсе `IProducer<out T>` объявили метод `void Accept(T item)`. Что скажет компилятор?
options:
  - "Ошибку: ковариантный параметр нельзя использовать во входной позиции"
  - "Ничего, это допустимо"
  - "Предупреждение о производительности"
  - "Ошибку: в интерфейсах нельзя объявлять методы с параметрами"
answer: 0
explain: |
  `out T` может стоять только в результатах методов. Иначе через `IProducer<object>` можно было бы передать в `IProducer<string>` не-строку.
```

::::
