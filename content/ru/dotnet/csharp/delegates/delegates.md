---
id: csharp.delegates.delegates
title: Делегаты, Action, Func и Predicate
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 1
requires: [csharp.collections.enumerable]
quickCheck: [delegate-signature, func-shape, multicast-result, removeall-count]
testMinutes: 6
---

::::warmup

```quiz
id: delegate-swap
type: output
prompt: Что выведет код?
code: |
  Func<int, int> op = Double;
  Console.WriteLine(op(5));
  op = Square;
  Console.WriteLine(op(5));

  int Double(int x) => x * 2;
  int Square(int x) => x * x;
answer: |
  10
  25
explain: |
  `op` — переменная, в которой хранится не число, а метод. Вызов `op(5)` вызывает тот метод, который лежит в переменной сейчас: сначала `Double`, потом `Square`.
variants:
  - code: |
      Func<int, int> op = Negate;
      Console.WriteLine(op(4));
      op = Next;
      Console.WriteLine(op(4));

      int Negate(int x) => -x;
      int Next(int x) => x + 1;
    answer: |
      -4
      5
    explain: |
      Вызов `op(4)` вызывает метод, который лежит в переменной в этот момент: сначала `Negate`, после присваивания — `Next`.
```

::::

::::part Делегат — переменная для метода

Представь метод сортировки, который должен уметь сортировать и по имени, и по цене, и по дате. Писать три метода сортировки глупо: алгоритм один, отличается только правило сравнения. Хорошо бы передать само **правило** в метод как аргумент. Но правило — это код, кусок логики. Как передать код?

Для этого есть **делегаты**. Обычная переменная хранит данные, а **делегат** хранит ссылку на **метод**. Метод можно положить в переменную, передать в другой метод как аргумент, вернуть из метода и вызвать позже.

Сначала объявляют **тип делегата** — описывают, какие методы он может хранить:

```csharp
delegate int Operation(int a, int b);  // методы: два int на входе, int на выходе
```

Затем создают переменную этого типа и кладут в неё подходящий метод — просто по имени, без скобок:

```csharp
Operation op = Add;           // ссылка на метод Add, сам метод не вызывается
Console.WriteLine(op(2, 3));  // 5 — вызов через делегат
op = Multiply;
Console.WriteLine(op(2, 3));  // 6

int Add(int a, int b) => a + b;
int Multiply(int a, int b) => a * b;
```

`op(2, 3)` — короткая запись `op.Invoke(2, 3)`. Запись `Add` без скобок называют **группой методов**: компилятор сам превращает её в объект делегата, длинная форма — `new Operation(Add)`.

Метод подходит делегату, если совпадают **типы параметров и тип результата**. Имена параметров и самого метода значения не имеют:

```csharp
bool IsEven(int n) => n % 2 == 0;       // подходит
bool IsLong(string s) => s.Length > 5;  // не подходит: параметр string
int Half(int n) => n / 2;               // не подходит: возвращает int

delegate bool Check(int value);
```

Для частых сигнатур в .NET есть готовые типы делегатов, их не нужно объявлять: `Func<int, int>` хранит метод, который принимает `int` и возвращает `int`, `Action` — метод без параметров и без результата. Подробно о них — в следующей части.

Главная польза — **передать поведение как аргумент**. Метод ниже не знает, что делать с элементами: это решает тот, кто его вызывает.

```csharp
int[] Apply(int[] items, Func<int, int> change)
{
    var result = new int[items.Length];
    for (int i = 0; i < items.Length; i++)
        result[i] = change(items[i]);
    return result;
}

Apply(new[] { 1, 2, 3 }, Double);  // 2, 4, 6
Apply(new[] { 1, 2, 3 }, Square);  // 1, 4, 9
```

Делегат — объект ссылочного типа, поэтому переменная делегата может быть `null`. Вызов `null`-делегата бросает `NullReferenceException`. Если метода может не быть, вызывают через `?.Invoke`: при `null` вызова просто не будет.

```csharp
Action? onDone = null;
onDone?.Invoke();  // ничего не происходит
onDone();          // NullReferenceException
```

![Делегат хранит метод](delegate-object.svg "Объект делегата хранит ссылку на метод и, для метода экземпляра, на объект, у которого его вызвать")

Делегат может хранить и метод **экземпляра**: тогда он помнит ещё и объект, у которого метод вызвать (`Target`). `Func<string> f = name.ToUpper;` при вызове выполнит `ToUpper` именно у строки `name`.

```quiz
id: delegate-signature
type: choice
prompt: |
  Объявлен делегат `delegate bool Check(int value);`. Какой метод можно присвоить переменной типа `Check`?
options:
  - "bool IsPositive(int n)"
  - "bool IsEmpty(string s)"
  - "int Sign(int n)"
  - "void Print(int value)"
answer: 0
explain: |
  Должны совпасть типы параметров и тип результата: один `int` на входе, `bool` на выходе. Имя параметра (`n` или `value`) значения не имеет.
variants:
  - prompt: |
      Объявлен делегат `delegate string Format(double value);`. Какой метод можно присвоить переменной типа `Format`?
    options:
      - "string ToMoney(double amount)"
      - "string ToMoney(int amount)"
      - "double Round(double value)"
      - "string ToMoney(double amount, string currency)"
    explain: |
      Нужен ровно один параметр `double` и результат `string`. Имя параметра значения не имеет, а лишний параметр или другой тип делают метод несовместимым.
```

```quiz
id: null-delegate
type: output
prompt: Что выведет код?
code: |
  Action? greet = null;
  greet?.Invoke();
  Console.WriteLine("дальше");
  greet = Hello;
  greet?.Invoke();

  void Hello() => Console.WriteLine("привет");
answer: |
  дальше
  привет
explain: |
  Пока в `greet` лежит `null`, `?.Invoke()` ничего не делает и не бросает исключения. После присваивания метода вызов срабатывает.
```

::::

::::part Action, Func и Predicate

Объявлять свой тип делегата под каждую сигнатуру неудобно, поэтому в .NET есть готовые обобщённые делегаты:

| Делегат | Какие методы хранит |
|---|---|
| `Action` | без параметров, `void` |
| `Action<T1, …, T16>` | до 16 параметров, `void` |
| `Func<TResult>` | без параметров, возвращает `TResult` |
| `Func<T1, …, T16, TResult>` | до 16 параметров, возвращает `TResult` |
| `Predicate<T>` | один параметр `T`, возвращает `bool` |
| `Comparison<T>` | два `T`, возвращает `int` для сортировки |

```csharp
Action save = Save;                      // void Save()
Action<string> log = Console.WriteLine;  // void WriteLine(string)
Func<DateTime> now = GetNow;             // DateTime GetNow()
Func<int, int, int> op = Add;            // int Add(int a, int b)
Predicate<int> even = IsEven;            // bool IsEven(int n)
Comparison<string> cmp = ByLength;       // int ByLength(string a, string b)
```

Правило для `Func`: **последний** параметр типа — тип результата, все остальные — типы параметров. `Func<string, int>` — метод, который принимает `string` и возвращает `int`.

`Predicate<T>` по смыслу то же, что `Func<T, bool>`, но это **разные типы**: переменную одного нельзя присвоить переменной другого. Так же несовместимы свой `delegate int Operation(int a, int b)` и `Func<int, int, int>`, хотя сигнатуры одинаковые. Поэтому в новом коде обычно используют `Func` и `Action`, а свои типы делегатов — когда имя делает код понятнее.

**Лямбда-выражение** — короткая запись метода прямо на месте, где нужен делегат. Слева параметры, справа после `=>` — результат:

```csharp
Func<int, int> square = x => x * x;  // один параметр — скобки не нужны
Func<int, int, int> add = (a, b) => a + b;
Func<int> answer = () => 42;         // без параметров — пустые скобки
Predicate<string> empty = s => s.Length == 0;
```

Типы параметров компилятор берёт из типа делегата. Подробно лямбды — в следующей теме, здесь достаточно этой записи.

**Методы `List<T>` с делегатами.** Многие методы коллекций принимают условие или действие:

```csharp
var numbers = new List<int> { 5, 2, 8, 1, 9, 4 };

int first = numbers.Find(n => n > 4);              // 5 — первый подходящий, иначе default
List<int> big = numbers.FindAll(n => n > 4);       // [5, 8, 9] — новый список
int index = numbers.FindIndex(n => n > 6);         // 2, иначе -1
bool any = numbers.Exists(n => n > 8);             // true
bool all = numbers.TrueForAll(n => n > 0);         // true
int removed = numbers.RemoveAll(n => n % 2 == 0);  // 3, удалены 2, 8, 4
numbers.Sort((a, b) => b.CompareTo(a));            // по убыванию: [9, 5, 1]
numbers.ForEach(n => Console.Write(n + " "));      // 9 5 1
```

`Sort` с `Comparison<T>` ждёт от метода сравнения: отрицательное число — `a` должен стоять раньше `b`, ноль — равны, положительное — `a` позже. Проще всего вернуть результат `CompareTo`: `a.CompareTo(b)` — по возрастанию, `b.CompareTo(a)` — по убыванию. У массивов есть такие же статические методы: `Array.Find`, `Array.FindAll`, `Array.Sort(array, comparison)`.

```quiz
id: func-shape
type: choice
prompt: Какую сигнатуру описывает Func<string, int, bool>?
options:
  - "Принимает string и int, возвращает bool"
  - "Принимает string, возвращает int и bool"
  - "Принимает bool, возвращает string и int"
  - "Принимает string, int и bool, ничего не возвращает"
answer: 0
explain: |
  У `Func` последний параметр типа — результат, все предыдущие — параметры метода.
variants:
  - prompt: Какую сигнатуру описывает Action<string, int>?
    options:
      - "Принимает string и int, ничего не возвращает"
      - "Принимает string, возвращает int"
      - "Принимает int, возвращает string"
      - "Ничего не принимает, возвращает string и int"
    explain: |
      `Action` всегда возвращает `void`, поэтому все его параметры типа — параметры метода.
```

```quiz
id: removeall-count
type: output
prompt: Что выведет код?
code: |
  var words = new List<string> { "кот", "собака", "ёж", "слон" };
  int removed = words.RemoveAll(w => w.Length <= 3);
  Console.WriteLine($"{removed}: {string.Join(",", words)}");
answer: "2: собака,слон"
explain: |
  `RemoveAll` удаляет все элементы, для которых условие возвращает `true` («кот» и «ёж»), и возвращает их количество.
variants:
  - code: |
      var numbers = new List<int> { 4, 7, 10, 3, 6 };
      int removed = numbers.RemoveAll(n => n % 2 == 0);
      Console.WriteLine($"{removed}: {string.Join(",", numbers)}");
    answer: "3: 7,3"
    explain: |
      Условие `true` у чётных чисел 4, 10 и 6 — они удалены. `RemoveAll` возвращает число удалённых, остаются 7 и 3.
```

```quiz
id: sort-comparison
type: output
prompt: Что выведет код?
code: |
  var words = new List<string> { "груша", "апельсин", "яблоко", "киви" };
  words.Sort((a, b) => a.Length.CompareTo(b.Length));
  Console.WriteLine(string.Join(",", words));
answer: "киви,груша,яблоко,апельсин"
explain: |
  Метод сравнения сравнивает длины: `a.Length.CompareTo(b.Length)` даёт отрицательное число, если `a` короче, — короткие слова встают раньше.
```

::::

::::part Многоадресные делегаты

Один делегат может хранить **несколько методов**. Оператор `+=` добавляет метод в конец списка вызовов, `-=` убирает его. При вызове методы выполняются **по порядку добавления**:

```csharp
Action<string>? log = ToConsole;
log += ToFile;
log("старт");  // ToConsole("старт"), затем ToFile("старт")

log -= ToConsole;
log?.Invoke("стоп");  // только ToFile("стоп")
```

![Список вызовов делегата](delegate-invocation-list.svg "+= создаёт новый делегат с более длинным списком вызовов, вызов проходит по списку по порядку")

Что важно знать:

- **Результат — от последнего метода.** Если делегат возвращает значение (`Func`), вызываются все методы, но результаты всех, кроме последнего, теряются. Поэтому многоадресность используют почти только с `Action` и событиями.
- **Исключение останавливает цепочку.** Если второй метод бросил исключение, третий не вызовется.
- **`-=` убирает последнее вхождение метода.** Убрать метод, которого в списке нет, — не ошибка, ничего не произойдёт.
- **Убрали все методы — получили `null`.** Поэтому переменную, из которой убирают методы, объявляют как `Action?` и вызывают через `?.Invoke`.
- **Делегаты неизменяемы.** `+=` не меняет существующий объект, а создаёт новый с более длинным списком и кладёт его в переменную — как `+=` у строк.

```quiz
id: multicast-result
type: output
prompt: Что выведет код?
code: |
  Func<int> get = One;
  get += Two;
  get += Three;
  Console.WriteLine(get());

  int One() { Console.Write("1 "); return 1; }
  int Two() { Console.Write("2 "); return 2; }
  int Three() { Console.Write("3 "); return 3; }
answer: "1 2 3 3"
explain: |
  Вызываются все три метода по порядку добавления, каждый печатает своё число. Результатом вызова делегата становится значение последнего метода — `3`.
variants:
  - code: |
      Func<int>? get = One;
      get += Two;
      get += One;
      get -= One;
      Console.WriteLine(get?.Invoke());

      int One() { Console.Write("1 "); return 1; }
      int Two() { Console.Write("2 "); return 2; }
    answer: "1 2 2"
    explain: |
      `-=` убирает последнее вхождение `One`, в списке остаются `One` и `Two`. Оба вызываются, а результатом становится значение последнего — `2`.
```

```quiz
id: multicast-empty
type: output
prompt: Что выведет код?
code: |
  Action? notify = Ping;
  notify -= Ping;
  notify -= Ping;
  Console.WriteLine(notify == null);

  void Ping() => Console.WriteLine("ping");
answer: "True"
explain: |
  Первый `-=` убрал единственный метод — делегат стал `null`. Второй `-=` убирает метод, которого нет, это не ошибка.
```

:::level middle

**Как устроен делегат.** Объявление `delegate int Operation(int a, int b)` компилятор превращает в класс — наследник `System.MulticastDelegate` с методом `Invoke`. Объект делегата хранит два поля: `Target` — объект, у которого вызывать метод (`null` для статического метода), и `Method` — описание самого метода (`MethodInfo`). У многоадресного делегата — массив таких пар, его возвращает `GetInvocationList()`.

**Неизменяемость на практике.** Если скопировать делегат в другую переменную и потом сделать `+=` у исходной, копия останется со старым списком: `+=` положил в исходную переменную новый объект.

**Все результаты многоадресного `Func`.** Чтобы получить результат каждого метода, перебирают `GetInvocationList()` и вызывают каждый элемент отдельно. Так же можно поймать исключение одного метода и продолжить остальные.

**Совместимость методов шире точного совпадения.** Метод, возвращающий `string`, можно присвоить `Func<object>`: результат-ссылка более конкретного типа подходит (ковариантность). Метод с параметром `object` можно присвоить `Action<string>` (контравариантность). Для значимых типов это не работает: метод, возвращающий `int`, не подходит к `Func<object>`, потому что `int` надо упаковать. Сами `Func<out TResult>` и `Action<in T>` объявлены вариантными, поэтому `Func<string>` можно присвоить переменной `Func<object>`.

**Равенство.** Два делегата равны, если у них одинаковые списки пар «объект — метод». Поэтому `-=` с новым делегатом того же метода находит и убирает его.

```quiz
id: delegate-copy
type: output
level: middle
prompt: Что выведет код?
code: |
  Action a = A;
  Action copy = a;
  a += B;
  copy();
  Console.WriteLine();
  a();

  void A() => Console.Write("A");
  void B() => Console.Write("B");
answer: |
  A
  AB
explain: |
  Делегаты неизменяемы: `a += B` создал новый объект со списком `A, B` и положил его в `a`. В `copy` остался прежний объект только с `A`.
```

:::

::::

::::practice

```quiz
id: filter-task
type: code
lang: csharp
prompt: |
  Допишите метод `Filter`: он возвращает новый список из элементов `items`, для которых условие `keep` возвращает `true`, в исходном порядке. Не используйте `FindAll` и LINQ.
starter: |
  public static class Items
  {
      public static List<int> Filter(List<int> items, Predicate<int> keep)
      {
      }
  }
tests: |
  Assert.Equal(new List<int> { 2, 4 }, Items.Filter(new List<int> { 1, 2, 3, 4 }, n => n % 2 == 0));
  Assert.Equal(new List<int> { 5, 9 }, Items.Filter(new List<int> { 5, 1, 9 }, n => n > 3));
  Assert.Equal(new List<int>(), Items.Filter(new List<int> { 1, 2 }, n => n > 10));
solution: |
  public static class Items
  {
      public static List<int> Filter(List<int> items, Predicate<int> keep)
      {
          var result = new List<int>();
          foreach (int item in items)
              if (keep(item))
                  result.Add(item);
          return result;
      }
  }
explain: |
  Условие приходит снаружи как делегат: `Filter` не знает, что именно проверяется, и вызывает `keep(item)` для каждого элемента. Так устроены `FindAll` и LINQ-метод `Where`.
variants:
  - prompt: |
      Допишите метод `Map`: он возвращает новый список, в котором каждый элемент `items` заменён результатом `change`, в исходном порядке. Не используйте `ConvertAll` и LINQ.
    starter: |
      public static class Items
      {
          public static List<string> Map(List<int> items, Func<int, string> change)
          {
          }
      }
    tests: |
      Assert.Equal(new List<string> { "1!", "2!" }, Items.Map(new List<int> { 1, 2 }, n => n + "!"));
      Assert.Equal(new List<string> { "чёт", "нечет" }, Items.Map(new List<int> { 4, 7 }, n => n % 2 == 0 ? "чёт" : "нечет"));
      Assert.Equal(new List<string>(), Items.Map(new List<int>(), n => n.ToString()));
    solution: |
      public static class Items
      {
          public static List<string> Map(List<int> items, Func<int, string> change)
          {
              var result = new List<string>();
              foreach (int item in items)
                  result.Add(change(item));
              return result;
          }
      }
    explain: |
      Преобразование приходит снаружи как `Func<int, string>`: `Map` вызывает его для каждого элемента и собирает результаты. Так устроены `ConvertAll` и LINQ-метод `Select`.
```

```quiz
id: pipeline-task
type: code
lang: csharp
prompt: |
  Допишите метод `Run`: он по очереди применяет к `value` все преобразования из `steps` — результат каждого шага передаётся в следующий — и возвращает итог. Пустой список шагов возвращает `value` без изменений.
starter: |
  public static class Pipeline
  {
      public static int Run(int value, List<Func<int, int>> steps)
      {
      }
  }
tests: |
  Assert.Equal(12, Pipeline.Run(5, new List<Func<int, int>> { x => x + 1, x => x * 2 }));
  Assert.Equal(11, Pipeline.Run(5, new List<Func<int, int>> { x => x * 2, x => x + 1 }));
  Assert.Equal(7, Pipeline.Run(7, new List<Func<int, int>>()));
solution: |
  public static class Pipeline
  {
      public static int Run(int value, List<Func<int, int>> steps)
      {
          foreach (var step in steps)
              value = step(value);
          return value;
      }
  }
explain: |
  Делегаты можно хранить в коллекции, как любые объекты. Многоадресный делегат здесь не подошёл бы: он вызывает все методы с одним и тем же аргументом и отдаёт только последний результат.
variants:
  - prompt: |
      Допишите метод `SortByLength`: он сортирует список на месте методом `Sort` со своим методом сравнения — короткие строки раньше, строки одной длины по алфавиту (`string.CompareOrdinal`).
    starter: |
      public static class Words
      {
          public static void SortByLength(List<string> words)
          {
          }
      }
    tests: |
      var a = new List<string> { "груша", "ёж", "кот", "арбуз", "ад" };
      Words.SortByLength(a);
      Assert.Equal(new List<string> { "ад", "ёж", "кот", "арбуз", "груша" }, a);
      var b = new List<string> { "bb", "a", "ab" };
      Words.SortByLength(b);
      Assert.Equal(new List<string> { "a", "ab", "bb" }, b);
    solution: |
      public static class Words
      {
          public static void SortByLength(List<string> words)
          {
              words.Sort(Compare);
          }

          private static int Compare(string a, string b)
          {
              int byLength = a.Length.CompareTo(b.Length);
              return byLength != 0 ? byLength : string.CompareOrdinal(a, b);
          }
      }
    explain: |
      `Sort` принимает `Comparison<string>` — метод, который по двум строкам говорит, какая раньше. Сначала сравниваются длины, и только при равных длинах — сами строки.
```

::::

::::traps

- **`op = Add` — ссылка на метод, `op = Add()` — вызов.** Без скобок метод не выполняется.
- **У `Func` результат — последний параметр типа.** `Func<int, string>` принимает `int` и возвращает `string`.
- **Вызов `null`-делегата бросает `NullReferenceException`.** Если метода может не быть — `?.Invoke()`.
- **`Predicate<T>` и `Func<T, bool>` — разные типы**, как и свой делегат с той же сигнатурой.
- **Многоадресный `Func` возвращает результат только последнего метода**, а исключение в одном методе не даёт вызвать следующие.
- **Делегаты неизменяемы:** `+=` создаёт новый объект, копия в другой переменной остаётся прежней.

::::

::::summary

```quiz
id: delegates-recall
type: recall
prompt: Что такое делегат, чем отличаются Action, Func и Predicate и как работают многоадресные делегаты?
answer: |
  **Делегат** — объект ссылочного типа, который хранит ссылку на метод (и на объект `Target`, если метод экземпляра). Тип делегата задаёт сигнатуру: метод подходит, если совпадают типы параметров и результата. Метод кладут по имени без скобок, вызывают `d(...)` или `d.Invoke(...)`; `null`-делегат при вызове бросает `NullReferenceException`, поэтому `d?.Invoke()`. Делегаты позволяют передать поведение как аргумент.
  **Готовые делегаты:** `Action<...>` — методы с `void`; `Func<..., TResult>` — последний параметр типа это результат; `Predicate<T>` — условие `T → bool`; `Comparison<T>` — сравнение для сортировки. Типы с одной сигнатурой между собой несовместимы. Их принимают `List<T>.Find/FindAll/RemoveAll/Exists/Sort/ForEach`. Лямбда `x => x * 2` — короткая запись метода для делегата.
  **Многоадресность:** `+=` добавляет метод в список вызовов, `-=` убирает последнее вхождение; методы вызываются по порядку, результат — от последнего, исключение останавливает цепочку, пустой делегат — `null`. Делегаты неизменяемы: `+=` создаёт новый объект.
```

::::

::::test

```quiz
id: test-delegate-what
type: choice
part: "Делегат — переменная для метода"
prompt: Что хранит переменная типа делегата?
options:
  - "Ссылку на метод, а для метода экземпляра ещё и на объект"
  - "Результат последнего вызова метода"
  - "Копию кода метода"
  - "Имя метода в виде строки"
answer: 0
explain: |
  Делегат — объект, который знает, какой метод и у какого объекта вызвать. Вызов выполняется каждый раз заново.
```

```quiz
id: test-method-group
type: find-bug
part: "Делегат — переменная для метода"
prompt: В какой строке ошибка компиляции?
code: |
  Func<int, int> twice = Twice;
  Func<int, int> next = Next();
  Console.WriteLine(twice(next(1)));

  int Twice(int x) => x * 2;
  int Next(int x) => x + 1;
answer: 2
explain: |
  `Next()` — попытка вызвать метод без аргумента, а не ссылка на него. Чтобы положить метод в делегат, пишут имя без скобок: `Func<int, int> next = Next;`.
variants:
  - code: |
      Action<string> show = Print;
      Func<int> roll = Roll();
      show(roll().ToString());

      void Print(string text) => Console.WriteLine(text);
      int Roll() => 4;
    explain: |
      `Roll()` вызывает метод и даёт `int`, а переменной нужен делегат `Func<int>`. Ссылка на метод пишется без скобок: `Func<int> roll = Roll;`.
```

```quiz
id: test-apply
type: output
part: "Делегат — переменная для метода"
prompt: Что выведет код?
code: |
  Console.WriteLine(Apply(3, Add10) + Apply(3, Triple));

  int Apply(int value, Func<int, int> f) => f(f(value));
  int Add10(int x) => x + 10;
  int Triple(int x) => x * 3;
answer: "50"
explain: |
  `Apply` вызывает переданный метод дважды: `Add10(Add10(3))` = 23, `Triple(Triple(3))` = 27, сумма 50.
variants:
  - code: |
      Console.WriteLine(Apply(2, Square) - Apply(2, Minus1));

      int Apply(int value, Func<int, int> f) => f(f(value));
      int Square(int x) => x * x;
      int Minus1(int x) => x - 1;
    answer: "16"
    explain: |
      `Apply` вызывает переданный метод дважды: `Square(Square(2))` = 16, `Minus1(Minus1(2))` = 0, разность 16.
```

```quiz
id: test-null-invoke
type: choice
part: "Делегат — переменная для метода"
prompt: |
  В поле `Action? onSaved` может не быть метода. Как его безопасно вызвать?
options:
  - "onSaved?.Invoke();"
  - "onSaved();"
  - "onSaved.Invoke();"
  - "onSaved ?? Invoke();"
answer: 0
explain: |
  `?.` вызывает `Invoke`, только если делегат не `null`. Обычный вызов `null`-делегата бросает `NullReferenceException`.
```

```quiz
id: test-func-last
type: choice
part: "Action, Func и Predicate"
prompt: Какой делегат подходит методу `bool IsAdult(Person p)`?
options:
  - "Func<Person, bool>"
  - "Func<bool, Person>"
  - "Action<Person, bool>"
  - "Action<Person>"
answer: 0
explain: |
  У `Func` последний параметр типа — результат. `Action` возвращает `void`, поэтому не подходит методу с результатом. Подошёл бы и `Predicate<Person>`.
variants:
  - prompt: Какой делегат подходит методу `void Save(string path, byte[] data)`?
    options:
      - "Action<string, byte[]>"
      - "Func<string, byte[]>"
      - "Func<string, byte[], void>"
      - "Predicate<string>"
    explain: |
      Методы без результата хранит `Action`, его параметры типа — параметры метода. `void` нельзя указать параметром типа `Func`.
```

```quiz
id: test-predicate-func
type: choice
part: "Action, Func и Predicate"
prompt: |
  Есть `Func<int, bool> isEven = IsEven;`. Можно ли написать `Predicate<int> p = isEven;`?
options:
  - "Нет, это разные типы делегатов, хотя сигнатура одинаковая"
  - "Да, сигнатуры совпадают"
  - "Да, но только через приведение (Predicate<int>)isEven"
  - "Нет, Predicate не может хранить метод с параметром int"
answer: 0
explain: |
  Типы делегатов несовместимы, даже если описывают одинаковые методы. Зато метод `IsEven` можно положить в оба: `Predicate<int> p = IsEven;`.
```

```quiz
id: test-find
type: output
part: "Action, Func и Predicate"
prompt: Что выведет код?
code: |
  var prices = new List<int> { 120, 80, 300, 95 };
  int cheap = prices.Find(p => p < 100);
  int none = prices.Find(p => p > 1000);
  int index = prices.FindIndex(p => p > 1000);
  Console.WriteLine($"{cheap} {none} {index}");
answer: "80 0 -1"
explain: |
  `Find` возвращает первый подходящий элемент, а если такого нет — `default(T)`, для `int` это 0. `FindIndex` без совпадений возвращает −1.
variants:
  - code: |
      var names = new List<string> { "Анна", "Борис", "Вера" };
      string? found = names.Find(n => n.StartsWith("Б"));
      string? none = names.Find(n => n.StartsWith("Я"));
      Console.WriteLine($"{found} {none == null} {names.Exists(n => n.Length > 4)}");
    answer: "Борис True True"
    explain: |
      `Find` возвращает первый подходящий элемент, без совпадений — `default(T)`, для строк это `null`. `Exists` истинно: у «Борис» длина 5.
```

```quiz
id: test-sort-desc
type: output
part: "Action, Func и Predicate"
prompt: Что выведет код?
code: |
  var scores = new List<int> { 70, 95, 60, 85 };
  scores.Sort((a, b) => b.CompareTo(a));
  Console.WriteLine(string.Join(" ", scores));
answer: "95 85 70 60"
explain: |
  `b.CompareTo(a)` переворачивает обычный порядок: большее число получается «меньше» и встаёт раньше. Это сортировка по убыванию.
```

```quiz
id: test-lambda-syntax
type: choice
part: "Action, Func и Predicate"
prompt: Какое объявление не скомпилируется?
options:
  - "Func<int, int> f = (a, b) => a + b;"
  - "Func<int, int> f = x => x + 1;"
  - "Func<int> f = () => 7;"
  - "Func<int, int, int> f = (a, b) => a * b;"
answer: 0
explain: |
  `Func<int, int>` описывает метод с одним параметром `int`, а у лямбды два параметра. Для двух параметров нужен `Func<int, int, int>`.
```

```quiz
id: test-multicast-order
type: output
part: "Многоадресные делегаты"
prompt: Что выведет код?
code: |
  Action<string> say = Upper;
  say += Lower;
  say += Upper;
  say("Ok");

  void Upper(string s) => Console.Write(s.ToUpper() + " ");
  void Lower(string s) => Console.Write(s.ToLower() + " ");
answer: "OK ok OK"
explain: |
  Методы вызываются в порядке добавления, и один метод может стоять в списке несколько раз.
variants:
  - code: |
      Action<string>? say = Upper;
      say += Lower;
      say += Upper;
      say -= Upper;
      say?.Invoke("Ok");

      void Upper(string s) => Console.Write(s.ToUpper() + " ");
      void Lower(string s) => Console.Write(s.ToLower() + " ");
    answer: "OK ok"
    explain: |
      `-=` убирает последнее вхождение `Upper`, в списке остаются `Upper` и `Lower` в этом порядке.
```

```quiz
id: test-multicast-exception
type: choice
part: "Многоадресные делегаты"
prompt: В многоадресном делегате три метода. Второй бросает исключение. Что будет с третьим?
options:
  - "Не вызовется: исключение прерывает вызов делегата"
  - "Вызовется, исключение будет брошено после всех методов"
  - "Вызовется, а исключение будет проглочено"
  - "Вызовется раньше второго"
answer: 0
explain: |
  Вызов делегата — обычный последовательный вызов методов списка. Исключение выходит из него сразу, оставшиеся методы не выполняются.
```

```quiz
id: test-multicast-func-use
type: choice
part: "Многоадресные делегаты"
prompt: Почему многоадресность почти не используют с Func?
options:
  - "Вызываются все методы, но возвращается результат только последнего"
  - "Func нельзя объединять оператором +="
  - "Func вызывает только первый метод списка"
  - "Результаты складываются, и это неожиданно"
answer: 0
explain: |
  Результаты остальных методов теряются. Многоадресность удобна для `Action` и событий, где результата нет.
```

```quiz
id: test-invocation-list
type: choice
part: "Многоадресные делегаты"
level: middle
prompt: Как получить результат каждого метода многоадресного Func<int>?
options:
  - "Перебрать GetInvocationList() и вызвать каждый делегат отдельно"
  - "Вызвать делегат: он вернёт массив результатов"
  - "Привести результат вызова к int[]"
  - "Никак, промежуточные результаты недоступны"
answer: 0
explain: |
  `GetInvocationList()` возвращает массив делегатов, по одному на метод. Вызывая их по одному, можно собрать все результаты или поймать исключение отдельного метода.
```

```quiz
id: test-variance
type: choice
part: "Многоадресные делегаты"
level: middle
prompt: |
  Есть метод `string GetName()`. Какое присваивание не скомпилируется?
options:
  - "Func<int> f = GetName;"
  - "Func<string> f = GetName;"
  - "Func<object> f = GetName;"
  - "Func<IComparable> f = GetName;"
answer: 0
explain: |
  Метод с результатом-ссылкой можно присвоить делегату с более общим типом результата: `string` — это `object` и `IComparable`. А `string` в `int` не превращается.
```

::::
