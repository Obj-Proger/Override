---
id: csharp.delegates.lambdas
title: Лямбды и замыкания
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 2
requires: [csharp.delegates.delegates]
quickCheck: [loop-capture, capture-later, counter-state, lambda-body]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-capture
type: output
prompt: Что выведет код?
code: |
  int bonus = 10;
  Func<int, int> addBonus = x => x + bonus;
  bonus = 100;
  Console.WriteLine(addBonus(1));
answer: "101"
explain: |
  Лямбда запоминает не значение `bonus`, а саму переменную. При вызове она читает текущее значение — уже 100.
variants:
  - code: |
      string greeting = "Привет";
      Func<string, string> greet = name => greeting + ", " + name;
      greeting = "Пока";
      Console.WriteLine(greet("Аня"));
    answer: "Пока, Аня"
    explain: |
      Лямбда захватила переменную `greeting`, а не её значение на момент создания. При вызове в переменной уже «Пока».
```

::::

::::part Лямбда-выражения

**Лямбда** — анонимный метод, записанный прямо там, где нужен делегат. Слева от `=>` параметры, справа тело.

У лямбды бывает два вида тела:

```csharp
// лямбда-выражение: справа одно выражение, его значение и есть результат
Func<int, int> square = x => x * x;

// лямбда с блоком: фигурные скобки, несколько операторов, явный return
Func<int, string> describe = x =>
{
    if (x < 0) return "отрицательное";
    if (x == 0) return "ноль";
    return "положительное";
};
```

Варианты записи параметров:

```csharp
Func<int> seven = () => 7;                          // без параметров — пустые скобки
Func<int, int> next = x => x + 1;                   // один параметр — скобки можно опустить
Func<int, int, int> add = (a, b) => a + b;          // несколько — скобки обязательны
Func<int, int, int> sub = (int a, int b) => a - b;  // типы можно указать явно
Func<int, int, int> first = (a, _) => a;            // _ — параметр не нужен
Action<string> print = s => Console.WriteLine(s);   // void-делегат: результат выражения отбрасывается
```

Обычно типы параметров компилятор берёт из **типа делегата** слева. Поэтому `var f = x => x + 1;` не скомпилируется: непонятно, какой тип у `x`. Если указать типы параметров, `var` работает — компилятор сам выберет `Func` или `Action`:

```csharp
var twice = (int x) => x * 2;                  // Func<int, int>
var log = (string s) => Console.WriteLine(s);  // Action<string>
```

Лямбду, которая только вызывает метод с теми же аргументами, можно заменить самим методом: `s => Console.WriteLine(s)` и `Console.WriteLine` делают одно и то же.

Лямбда — удобная запись, не новая возможность: её можно передать везде, где ждут делегат того же вида. Чаще всего — как аргумент: `list.RemoveAll(x => x < 0)`, `list.Sort((a, b) => a.Length.CompareTo(b.Length))`.

Старая запись того же самого — **анонимный метод**: `delegate (int x) { return x * 2; }`. В новом коде его заменили лямбды.

**Лямбда или локальная функция?** Локальная функция — именованный метод внутри метода. Она может быть рекурсивной, обобщённой и вызываться до своего объявления, и ей не нужен объект делегата, если её просто вызывают. Лямбду выбирают, когда нужно передать короткое действие как аргумент.

```quiz
id: lambda-body
type: choice
prompt: Какое объявление не скомпилируется?
options:
  - "Func<int, int> f = x => { x * 2; };"
  - "Func<int, int> f = x => x * 2;"
  - "Func<int, int> f = x => { return x * 2; };"
  - "Func<int, int> f = (int x) => x * 2;"
answer: 0
explain: |
  В фигурных скобках — блок операторов, и результат нужно вернуть через `return`. Без скобок тело — одно выражение, его значение и есть результат.
variants:
  - prompt: Какое объявление не скомпилируется?
    options:
      - "var f = x => x + 1;"
      - "var f = (int x) => x + 1;"
      - "Func<int, int> f = x => x + 1;"
      - "Func<int, int> f = (x) => x + 1;"
    explain: |
      Без типа делегата слева и без типов параметров компилятор не знает, какой тип у `x`. С `(int x)` он сам выведет `Func<int, int>`.
```

```quiz
id: lambda-statement
type: output
prompt: Что выведет код?
code: |
  Func<int, int, int> max = (a, b) =>
  {
      if (a > b) return a;
      return b;
  };
  Func<int, int> clamp = x => max(x, 0);
  Console.WriteLine($"{clamp(-5)} {clamp(7)}");
answer: "0 7"
explain: |
  `clamp` вызывает делегат `max` с нулём: отрицательные числа превращаются в 0, остальные не меняются.
```

::::

::::part Замыкания

Лямбда может использовать **внешние переменные** — локальные переменные и параметры метода, в котором она объявлена. Такая лямбда называется **замыканием**, а про переменные говорят, что они **захвачены**.

Главное правило: **захватывается переменная, а не её значение**. Лямбда читает и меняет ту же самую переменную, что и внешний код:

```csharp
int limit = 5;
Predicate<int> tooBig = x => x > limit;
Console.WriteLine(tooBig(7));  // True

limit = 10;
Console.WriteLine(tooBig(7));  // False: лямбда видит новое значение

int count = 0;
Action increment = () => count++;
increment();
increment();
Console.WriteLine(count);  // 2: лямбда изменила внешнюю переменную
```

Захваченная переменная **живёт, пока жив делегат**, даже если метод, где она объявлена, уже завершился. На этом строят «фабрики» функций со своим состоянием:

```csharp
Func<int> MakeCounter()
{
    int value = 0;         // обычно исчезла бы после return
    return () => ++value;  // но её держит возвращённая лямбда
}

var a = MakeCounter();
var b = MakeCounter();
Console.WriteLine(a());  // 1
Console.WriteLine(a());  // 2
Console.WriteLine(b());  // 1: у каждого вызова MakeCounter своя value
```

Каждый вызов `MakeCounter` создаёт **новую** переменную `value`, поэтому у счётчиков `a` и `b` состояние раздельное. А две лямбды, созданные в одном вызове, разделяют одну переменную:

```csharp
int total = 0;
Action add5 = () => total += 5;
Func<int> read = () => total;
add5();
Console.WriteLine(read());  // 5: обе лямбды работают с одной total
```

Из-за этого замыкание легко сделать непредсказуемым: значение зависит от того, что и когда сделали с переменной снаружи. Если лямбде нужно значение на момент создания, его копируют в отдельную переменную, которую больше никто не меняет.

```quiz
id: capture-later
type: output
prompt: Что выведет код?
code: |
  int factor = 2;
  Func<int, int> scale = x => x * factor;
  int a = scale(5);
  factor = 3;
  int b = scale(5);
  Console.WriteLine($"{a} {b}");
answer: "10 15"
explain: |
  Лямбда захватила переменную `factor`. Первый вызов прочитал 2, второй — уже 3.
variants:
  - code: |
      int factor = 2;
      int saved = factor;
      Func<int, int> scale = x => x * saved;
      int a = scale(5);
      factor = 3;
      int b = scale(5);
      Console.WriteLine($"{a} {b}");
    answer: "10 10"
    explain: |
      Лямбда захватила `saved`, а меняется `factor`. Копия в отдельной переменной сохранила значение на момент создания лямбды.
```

```quiz
id: counter-state
type: output
prompt: Что выведет код?
code: |
  var first = MakeCounter();
  var second = MakeCounter();
  first();
  first();
  second();
  Console.WriteLine($"{first()} {second()}");

  Func<int> MakeCounter()
  {
      int value = 0;
      return () => ++value;
  }
answer: "3 2"
explain: |
  Каждый вызов `MakeCounter` создаёт свою переменную `value`, и её держит возвращённая лямбда. `first` вызван трижды, `second` — дважды.
variants:
  - code: |
      int value = 0;
      Func<int> first = () => ++value;
      Func<int> second = () => ++value;
      first();
      first();
      second();
      Console.WriteLine($"{first()} {second()}");
    answer: "4 5"
    explain: |
      Обе лямбды захватили одну и ту же переменную `value`, поэтому считают вместе: всего пять увеличений.
```

::::

::::part Ловушка с переменной цикла

Самая известная ошибка с замыканиями — лямбды, созданные в цикле `for`:

```csharp
var actions = new List<Action>();
for (int i = 0; i < 3; i++)
    actions.Add(() => Console.Write(i + " "));

foreach (var action in actions)
    action();  // 3 3 3, а не 0 1 2
```

У цикла `for` **одна** переменная `i` на весь цикл. Все три лямбды захватили её, а не её значения на каждой итерации. Лямбды вызываются после цикла — когда `i` уже равна 3.

![Захват переменной цикла](closure-loop.svg "В for все лямбды держат одну переменную i, а копия внутри тела цикла новая на каждой итерации")

Исправление — скопировать значение в переменную, объявленную **внутри тела** цикла. Такая переменная создаётся заново на каждой итерации, и каждая лямбда захватывает свою:

```csharp
for (int i = 0; i < 3; i++)
{
    int copy = i;  // новая переменная на каждой итерации
    actions.Add(() => Console.Write(copy + " "));
}
// 0 1 2
```

**`foreach` этой ловушки не имеет** (с C# 5): переменная `foreach` создаётся заново на каждой итерации.

```csharp
foreach (int n in new[] { 0, 1, 2 })
    actions.Add(() => Console.Write(n + " "));  // 0 1 2
```

Ловушка проявляется, только если лямбду вызывают **после** изменения переменной. Если лямбда выполняется сразу внутри итерации, например `list.Find(x => x > i)`, она видит текущее значение `i`, и всё работает. Опасно сохранять лямбды на потом: в список, в поле, в обработчик события или в задачу, которая выполнится позже.

В `for` по индексам ловушка бывает ещё и с исключением: `() => items[i]` после цикла обратится к `items[items.Length]` и бросит `IndexOutOfRangeException`.

```quiz
id: loop-capture
type: output
prompt: Что выведет код?
code: |
  var printers = new List<Action>();
  for (int i = 1; i <= 3; i++)
      printers.Add(() => Console.Write(i));
  foreach (var p in printers)
      p();
answer: "444"
explain: |
  У цикла `for` одна переменная `i`, и все лямбды захватили её. Вызываются они после цикла, когда условие `i <= 3` уже ложно — `i` равна 4.
variants:
  - code: |
      var printers = new List<Action>();
      for (int i = 1; i <= 3; i++)
      {
          int copy = i;
          printers.Add(() => Console.Write(copy));
      }
      foreach (var p in printers)
          p();
    answer: "123"
    explain: |
      `copy` объявлена в теле цикла и создаётся заново на каждой итерации, поэтому каждая лямбда захватила свою переменную со своим значением.
  - code: |
      var printers = new List<Action>();
      foreach (int i in new[] { 1, 2, 3 })
          printers.Add(() => Console.Write(i));
      foreach (var p in printers)
          p();
    answer: "123"
    explain: |
      Переменная `foreach` создаётся заново на каждой итерации, поэтому каждая лямбда захватила свою `i`.
```

```quiz
id: loop-immediate
type: output
prompt: Что выведет код?
code: |
  var numbers = new List<int> { 5, 1, 8, 3 };
  for (int i = 0; i < 3; i++)
      Console.Write(numbers.FindIndex(x => x > i * 3) + " ");
answer: "0 0 2"
explain: |
  Здесь лямбда вызывается сразу, внутри той же итерации, и видит текущее `i`: ищется первый элемент больше 0, больше 3 и больше 6. Ловушка с переменной цикла проявляется, только когда лямбды вызывают позже.
```

:::level middle

**Что генерирует компилятор.** Захваченные переменные перестают быть локальными: компилятор создаёт скрытый класс (его называют display class), переменные становятся его полями, а лямбда — его методом. Все обращения к переменной в методе идут к полю этого объекта. Отсюда сразу всё поведение замыканий: лямбда и внешний код работают с одним полем, а объект живёт, пока на него ссылается делегат.

**Один объект на область видимости.** Переменные одной области (например, тела метода) попадают в один объект, даже если их захватили разные лямбды. Поэтому лямбда, которой нужна маленькая переменная, может держать в памяти и большую, захваченную соседней лямбдой. Переменная тела цикла — своя область, поэтому на каждой итерации создаётся новый объект.

**Цена.** Лямбда без захвата кэшируется компилятором в статическом поле: делегат создаётся один раз. Замыкание при каждом выполнении создаёт объект для переменных и новый делегат — это выделения памяти в горячем коде. Модификатор **`static`** перед лямбдой (`static x => x * 2`) запрещает захват: случайный захват станет ошибкой компиляции.

**Захват `this`.** Лямбда в методе экземпляра, которая обращается к полям, захватывает `this` — весь объект. Если такой делегат хранится дольше объекта (например, подписан на событие долгоживущего объекта), объект не соберёт сборщик мусора.

```quiz
id: shared-scope
type: output
level: middle
prompt: Что выведет код?
code: |
  var actions = new List<Action>();
  int shared = 0;
  for (int i = 0; i < 3; i++)
  {
      int local = i;
      actions.Add(() => Console.Write($"{local}{shared} "));
      shared++;
  }
  foreach (var a in actions)
      a();
answer: "03 13 23"
explain: |
  `local` объявлена в теле цикла — у каждой лямбды своя. `shared` объявлена снаружи — она одна на все лямбды и к моменту вызова равна 3.
```

:::

::::

::::practice

```quiz
id: counter-task
type: code
lang: csharp
prompt: |
  Допишите метод `MakeCounter`: он возвращает функцию, которая при каждом вызове выдаёт следующее число, начиная со `start`: `start`, `start + 1`, `start + 2`… У каждого счётчика, созданного отдельным вызовом, своё состояние.
starter: |
  public static class Counters
  {
      public static Func<int> MakeCounter(int start)
      {
      }
  }
tests: |
  var a = Counters.MakeCounter(5);
  var b = Counters.MakeCounter(100);
  Assert.Equal(5, a());
  Assert.Equal(6, a());
  Assert.Equal(100, b());
  Assert.Equal(7, a());
solution: |
  public static class Counters
  {
      public static Func<int> MakeCounter(int start)
      {
          int next = start;
          return () => next++;
      }
  }
explain: |
  Лямбда захватывает переменную `next`, и та живёт, пока жив счётчик. Каждый вызов `MakeCounter` создаёт новую переменную, поэтому счётчики независимы. Можно захватить и сам параметр: `return () => start++;`.
variants:
  - prompt: |
      Допишите метод `MakeAccumulator`: он возвращает функцию, которая прибавляет переданное число к накопленной сумме и возвращает новую сумму. Сумма начинается с нуля, у каждого накопителя своя.
    starter: |
      public static class Counters
      {
          public static Func<int, int> MakeAccumulator()
          {
          }
      }
    tests: |
      var a = Counters.MakeAccumulator();
      var b = Counters.MakeAccumulator();
      Assert.Equal(5, a(5));
      Assert.Equal(8, a(3));
      Assert.Equal(10, b(10));
      Assert.Equal(7, a(-1));
    solution: |
      public static class Counters
      {
          public static Func<int, int> MakeAccumulator()
          {
              int sum = 0;
              return x => sum += x;
          }
      }
    explain: |
      Переменная `sum` захвачена лямбдой и сохраняется между вызовами. Присваивание `sum += x` — выражение, его значение (новая сумма) и возвращает лямбда.
```

```quiz
id: multipliers-task
type: code
lang: csharp
prompt: |
  Допишите метод `Multipliers`: он возвращает список из `count` функций, где функция с индексом `k` умножает аргумент на `k + 1`. Список строится циклом `for`, а функции вызывают уже после его завершения.
starter: |
  public static class Factory
  {
      public static List<Func<int, int>> Multipliers(int count)
      {
      }
  }
tests: |
  var m = Factory.Multipliers(3);
  Assert.Equal(3, m.Count);
  Assert.Equal(10, m[0](10));
  Assert.Equal(20, m[1](10));
  Assert.Equal(30, m[2](10));
solution: |
  public static class Factory
  {
      public static List<Func<int, int>> Multipliers(int count)
      {
          var result = new List<Func<int, int>>();
          for (int i = 0; i < count; i++)
          {
              int factor = i + 1;
              result.Add(x => x * factor);
          }
          return result;
      }
  }
explain: |
  Если захватить `i` напрямую, все функции умножат на `count + 1`: у `for` одна переменная на весь цикл. Переменная `factor` объявлена в теле и создаётся заново на каждой итерации.
variants:
  - prompt: |
      Допишите метод `Adders`: он возвращает список функций, по одной на каждый элемент `steps`; функция с индексом `k` прибавляет к аргументу `steps[k]`. Список строится циклом `for` по индексам, а функции вызывают уже после его завершения.
    starter: |
      public static class Factory
      {
          public static List<Func<int, int>> Adders(int[] steps)
          {
          }
      }
    tests: |
      var a = Factory.Adders(new[] { 1, 10, 100 });
      Assert.Equal(3, a.Count);
      Assert.Equal(1, a[0](0));
      Assert.Equal(15, a[1](5));
      Assert.Equal(105, a[2](5));
    solution: |
      public static class Factory
      {
          public static List<Func<int, int>> Adders(int[] steps)
          {
              var result = new List<Func<int, int>>();
              for (int i = 0; i < steps.Length; i++)
              {
                  int step = steps[i];
                  result.Add(x => x + step);
              }
              return result;
          }
      }
    explain: |
      Лямбда `x => x + steps[i]` захватила бы общую `i`, и после цикла каждая функция обратилась бы к `steps[steps.Length]` — `IndexOutOfRangeException`. Копия значения в теле цикла у каждой функции своя.
```

::::

::::traps

- **Лямбда захватывает переменную, а не значение.** Изменения после создания лямбды она увидит.
- **У `for` одна переменная на весь цикл.** Лямбды, сохранённые в цикле и вызванные после, видят последнее значение. Копируйте в переменную внутри тела. `foreach` создаёт переменную на каждой итерации.
- **Тело в фигурных скобках требует `return`**, тело-выражение — нет.
- **`var f = x => ...` не компилируется**: нужен тип делегата слева или типы параметров.
- **Захваченная переменная живёт, пока жив делегат**, — лямбда в долгоживущем обработчике держит в памяти и то, что захватила.

::::

::::summary

```quiz
id: lambdas-recall
type: recall
prompt: Как записываются лямбды, что такое замыкание и в чём ловушка с переменной цикла?
answer: |
  **Лямбда** — анонимный метод для делегата: `x => x * 2` (тело-выражение, его значение — результат) или `x => { ...; return ...; }` (блок с `return`). Скобки у параметров обязательны, если их не один; `_` — ненужный параметр. Типы параметров берутся из типа делегата; `var f = (int x) => x * 2` работает, `var f = x => ...` — нет.
  **Замыкание** — лямбда, захватившая внешние локальные переменные или параметры. Захватывается переменная, а не значение: лямбда видит последующие изменения и может менять переменную сама. Переменная живёт, пока жив делегат, — так делают счётчики. Каждый вызов метода создаёт новые переменные, а лямбды одного вызова делят их между собой. Компилятор переносит такие переменные в поля скрытого класса.
  **Ловушка цикла**: у `for` одна переменная на весь цикл, поэтому лямбды, вызванные после цикла, видят её последнее значение. Исправление — копия в переменную внутри тела цикла. У `foreach` переменная новая на каждой итерации.
```

::::

::::test

```quiz
id: test-lambda-expression
type: output
part: "Лямбда-выражения"
prompt: Что выведет код?
code: |
  Func<int, int, int> f = (a, _) => a * 10;
  Func<int> g = () => f(3, 99) + 1;
  Console.WriteLine(g());
answer: "31"
explain: |
  `_` — ненужный параметр: значение 99 не используется. `f(3, 99)` = 30, лямбда `g` прибавляет 1.
variants:
  - code: |
      Func<int, int, int> f = (_, b) => b - 1;
      Func<int> g = () => f(99, 3) * 10;
      Console.WriteLine(g());
    answer: "20"
    explain: |
      `_` — ненужный параметр: значение 99 не используется. `f(99, 3)` = 2, лямбда `g` умножает на 10.
```

```quiz
id: test-var-lambda
type: choice
part: "Лямбда-выражения"
prompt: Какой тип выведет компилятор для `var check = (string s) => s.Length > 3;`?
options:
  - "Func<string, bool>"
  - "Predicate<string>"
  - "Func<bool, string>"
  - "Не скомпилируется: var нельзя использовать с лямбдой"
answer: 0
explain: |
  Когда типы параметров указаны, компилятор выбирает подходящий `Func` или `Action`. `Predicate<string>` он сам не выбирает, хотя такую лямбду можно присвоить и ему.
```

```quiz
id: test-lambda-return
type: find-bug
part: "Лямбда-выражения"
prompt: В какой строке ошибка компиляции?
code: |
  Func<int, string> grade = score =>
  {
      if (score >= 90) return "A";
      score >= 75 ? "B" : "C";
  };
  Console.WriteLine(grade(80));
answer: 4
explain: |
  В лямбде с блоком результат возвращают через `return`. Строка 4 — выражение без `return`, оно не может быть отдельным оператором. Нужно `return score >= 75 ? "B" : "C";`. Сообщение «не все пути возвращают значение» у строки 1 — следствие той же ошибки.
```

```quiz
id: test-method-instead
type: choice
part: "Лямбда-выражения"
prompt: |
  Чем можно заменить лямбду в `names.ForEach(n => Console.WriteLine(n));`, не изменив поведения?
options:
  - "names.ForEach(Console.WriteLine);"
  - "names.ForEach(Console.WriteLine());"
  - "names.ForEach(n => Console.WriteLine);"
  - "Ничем, ForEach принимает только лямбды"
answer: 0
explain: |
  Лямбда только передаёт аргумент в метод, поэтому можно передать сам метод. `ForEach` принимает любой подходящий делегат, а не только лямбду.
```

```quiz
id: test-capture-modify
type: output
part: "Замыкания"
prompt: Что выведет код?
code: |
  int total = 0;
  Action<int> add = x => total += x;
  add(5);
  add(7);
  total -= 2;
  add(1);
  Console.WriteLine(total);
answer: "11"
explain: |
  Лямбда и внешний код работают с одной переменной `total`: 5 + 7 − 2 + 1 = 11.
variants:
  - code: |
      int total = 10;
      Action<int> take = x => total -= x;
      take(3);
      total *= 2;
      take(4);
      Console.WriteLine(total);
    answer: "10"
    explain: |
      Лямбда и внешний код работают с одной переменной `total`: (10 − 3) · 2 − 4 = 10.
```

```quiz
id: test-capture-lifetime
type: choice
part: "Замыкания"
prompt: |
  Метод объявляет локальную переменную `int n = 0;` и возвращает лямбду `() => ++n`. Что происходит с `n` после выхода из метода?
options:
  - "Живёт, пока жива возвращённая лямбда, и сохраняет значение между её вызовами"
  - "Исчезает, и вызов лямбды бросит исключение"
  - "Каждый вызов лямбды создаёт новую n, равную 0"
  - "Лямбда получила копию значения 0 и не может её менять"
answer: 0
explain: |
  Захваченная переменная продолжает жить вместе с делегатом. На этом строят счётчики и другие функции с состоянием.
```

```quiz
id: test-two-factories
type: output
part: "Замыкания"
prompt: Что выведет код?
code: |
  var add2 = MakeAdder(2);
  var add5 = MakeAdder(5);
  Console.WriteLine(add2(add5(10)));

  Func<int, int> MakeAdder(int step) => x => x + step;
answer: "17"
explain: |
  Лямбда захватила параметр `step`, у каждого вызова `MakeAdder` он свой: `add5(10)` = 15, `add2(15)` = 17.
```

```quiz
id: test-snapshot
type: choice
part: "Замыкания"
prompt: |
  Лямбда использует переменную `rate`, которую позже меняют. Нужно, чтобы лямбда работала со значением на момент своего создания. Как это сделать?
options:
  - "Скопировать rate в новую переменную, которую больше не меняют, и захватить её"
  - "Ничего не делать: лямбда и так запоминает значение"
  - "Объявить rate как var"
  - "Вызвать лямбду через Invoke, а не напрямую"
answer: 0
explain: |
  Лямбда захватывает переменную, поэтому видит все её изменения. Отдельная переменная, которую никто не меняет, фактически хранит снимок значения.
```

```quiz
id: test-for-capture
type: output
part: "Ловушка с переменной цикла"
prompt: Что выведет код?
code: |
  var getters = new List<Func<int>>();
  for (int i = 0; i < 4; i += 2)
      getters.Add(() => i * 10);
  foreach (var g in getters)
      Console.Write(g() + " ");
answer: "40 40"
explain: |
  В список добавлены две лямбды (при `i` = 0 и 2), но обе захватили одну переменную `i`. Вызываются они после цикла, когда `i` = 4.
variants:
  - code: |
      var getters = new List<Func<int>>();
      for (int i = 0; i < 4; i += 2)
      {
          int value = i;
          getters.Add(() => value * 10);
      }
      foreach (var g in getters)
          Console.Write(g() + " ");
    answer: "0 20"
    explain: |
      `value` объявлена в теле цикла и на каждой итерации новая, поэтому лямбды захватили разные переменные со значениями 0 и 2.
```

```quiz
id: test-foreach-capture
type: choice
part: "Ловушка с переменной цикла"
prompt: Почему лямбды, сохранённые в цикле foreach, видят разные значения переменной цикла, а в цикле for — одно последнее?
options:
  - "У foreach переменная создаётся заново на каждой итерации, а у for она одна на весь цикл"
  - "foreach копирует коллекцию, а for — нет"
  - "Лямбды внутри for не компилируются в замыкания"
  - "for выполняет лямбды сразу, а foreach — после цикла"
answer: 0
explain: |
  Каждая лямбда в `foreach` захватывает свою переменную. В `for` все захватывают одну и ту же, и после цикла в ней последнее значение.
```

```quiz
id: test-for-index
type: choice
part: "Ловушка с переменной цикла"
prompt: |
  В цикле `for (int i = 0; i < items.Length; i++)` в список сохраняют лямбды `() => items[i]`. Что произойдёт, когда их вызовут после цикла?
options:
  - "IndexOutOfRangeException: все лямбды читают items[items.Length]"
  - "Каждая вернёт свой элемент"
  - "Все вернут последний элемент"
  - "Все вернут первый элемент"
answer: 0
explain: |
  После цикла общая переменная `i` равна `items.Length` — индекс за пределами массива.
```

```quiz
id: test-loop-safe
type: choice
part: "Ловушка с переменной цикла"
prompt: В каком случае лямбда в цикле for с захватом i работает правильно без копии переменной?
options:
  - "Когда лямбда выполняется сразу на той же итерации, например внутри list.Find(x => x > i)"
  - "Когда лямбду сохраняют в список и вызывают после цикла"
  - "Когда лямбду подписывают на событие"
  - "Никогда, захват i в for всегда ошибка"
answer: 0
explain: |
  Пока итерация не закончилась, `i` содержит текущее значение. Проблема появляется, только когда лямбду вызывают после изменения `i`.
```

```quiz
id: test-display-class
type: choice
part: "Ловушка с переменной цикла"
level: middle
prompt: Во что компилятор превращает локальную переменную, захваченную лямбдой?
options:
  - "В поле скрытого класса; лямбда становится его методом, а метод работает с этим полем"
  - "В статическое поле класса, где объявлен метод"
  - "В копию, которую лямбда получает при создании"
  - "Ни во что: лямбда читает стек вызвавшего метода"
answer: 0
explain: |
  Объект скрытого класса создаётся для области видимости переменной и живёт, пока на него ссылается делегат. Поэтому лямбда и метод видят одну переменную.
```

```quiz
id: test-static-lambda
type: choice
part: "Ловушка с переменной цикла"
level: middle
prompt: Что даёт модификатор static у лямбды, например `static x => x * 2`?
options:
  - "Запрещает захват внешних переменных и this: случайный захват станет ошибкой компиляции"
  - "Делает лямбду доступной из других классов"
  - "Заставляет лямбду выполниться один раз и запомнить результат"
  - "Разрешает лямбде менять захваченные переменные"
answer: 0
explain: |
  Лямбда без захвата не создаёт объект для переменных при каждом выполнении. `static` гарантирует это на уровне компилятора.
```

::::
