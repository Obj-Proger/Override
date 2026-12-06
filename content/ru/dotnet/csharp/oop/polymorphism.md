---
id: csharp.oop.polymorphism
title: "Полиморфизм: virtual, override, new"
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 7
requires: [csharp.oop.inheritance]
quickCheck: [override-call, new-hides, abstract-new, overload-vs-override]
testMinutes: 6
---

::::warmup

```quiz
id: override-call
type: output
prompt: Что выведет код?
code: |
  Animal pet = new Dog();
  Console.WriteLine(pet.Speak());

  class Animal
  {
      public virtual string Speak() => "...";
  }

  class Dog : Animal
  {
      public override string Speak() => "Гав";
  }
answer: Гав
explain: |
  Переменная имеет тип `Animal`, но объект — `Dog`. Для виртуального метода выбирается версия по настоящему типу объекта, а не по типу переменной.
variants:
  - code: |
      Animal pet = new Animal();
      Console.WriteLine(pet.Speak());

      class Animal
      {
          public virtual string Speak() => "...";
      }

      class Dog : Animal
      {
          public override string Speak() => "Гав";
      }
    answer: "..."
    explain: |
      Объект — обычный `Animal`, поэтому вызывается его версия метода.
```

::::

::::part virtual и override

В прошлой теме мы сложили разных сотрудников в один список `List<Employee>`. Теперь задача: посчитать площадь разных фигур — кругов, квадратов, треугольников. Хочется написать один цикл, который просто вызывает `shape.Area()` у каждой фигуры, а каждая фигура сама знает, как считать свою площадь.

Это и есть **полиморфизм**: один и тот же вызов делает разное в зависимости от того, какой объект на самом деле лежит в переменной.

Как это сделать:

1. В базовом классе метод помечают словом **`virtual`** — «наследник может заменить этот метод своим».
2. В наследнике пишут свою версию с тем же именем и словом **`override`** — «заменяю метод базового класса».

```csharp
Shape[] shapes = { new Circle { Radius = 1 }, new Square { Side = 2 } };
foreach (Shape shape in shapes)
    Console.WriteLine(shape.Area());  // 3.14..., затем 4

class Shape
{
    public virtual double Area() => 0;
}

class Circle : Shape
{
    public double Radius { get; init; }
    public override double Area() => Math.PI * Radius * Radius;
}

class Square : Shape
{
    public double Side { get; init; }
    public override double Area() => Side * Side;
}
```

Переменная `shape` в цикле объявлена как `Shape`. Но на первом шаге в ней лежит круг, и вызывается `Area` круга. На втором — квадрат, и вызывается `Area` квадрата.

Важно: какая версия выполнится, решается **во время работы программы**, по настоящему типу объекта, а не по типу переменной. Это называется **поздним связыванием**.

Что это даёт: чтобы добавить треугольник, достаточно написать нового наследника с `override`. Цикл трогать не нужно — он вообще ничего не знает о конкретных фигурах.

### Ещё несколько правил

- Внутри переопределения можно вызвать версию базового класса: `base.Area()`. Например, чтобы дополнить её, а не заменить целиком.
- Переопределить можно только метод, помеченный `virtual`, `abstract` (об этом ниже) или уже переопределённый `override`. Обычный метод переопределить нельзя — будет ошибка компиляции.
- Свойства тоже бывают `virtual`, и их тоже можно переопределять.

Ты уже встречал виртуальные методы: `ToString()`, `Equals()` и `GetHashCode()` объявлены в `object` как `virtual`, и многие классы их переопределяют. Поэтому `Console.WriteLine(x)` печатает у разных типов разное.

```quiz
id: base-in-override
type: output
prompt: Что выведет код?
code: |
  Report report = new DetailedReport();
  Console.WriteLine(report.Title());

  class Report
  {
      public virtual string Title() => "Отчёт";
  }

  class DetailedReport : Report
  {
      public override string Title() => base.Title() + " подробный";
  }
answer: Отчёт подробный
explain: |
  Вызов уходит в переопределение `DetailedReport`, а оно через `base.Title()` берёт текст базовой версии и дописывает своё.
```

::::

::::part new: сокрытие метода

Что будет, если в наследнике объявить метод с тем же именем, но **без** `override`? Тогда метод базового класса не заменяется, а **прячется**: у объекта становится два разных метода с одним именем. Чтобы показать, что так задумано, пишут слово **`new`**. Без него компилятор выдаст предупреждение, но работать будет так же.

Разница с `override` видна, когда объект лежит в переменной базового типа:

```csharp
Derived d = new Derived();
Base b = d;  // тот же самый объект

Console.WriteLine(d.Who());  // Derived
Console.WriteLine(b.Who());  // Base!

class Base
{
    public virtual string Who() => "Base";
}

class Derived : Base
{
    public new string Who() => "Derived";  // прячет метод Base, а не заменяет его
}
```

Объект один, а результаты разные. Почему:

- при `new` компилятор выбирает метод **по типу переменной**. Переменная `d` типа `Derived` — вызывается метод `Derived`. Переменная `b` типа `Base` — вызывается метод `Base`;
- будь там `override`, обе строки напечатали бы `Derived`: при `override` выбор идёт по настоящему типу объекта.

| | `override` | `new` |
|---|---|---|
| Что делает | заменяет метод базового класса | добавляет новый метод с тем же именем |
| Через переменную базового типа | вызывается версия наследника | вызывается версия базового класса |
| Когда выбирается | во время работы, по типу объекта | при компиляции, по типу переменной |

`new` нужен редко. Например, ты унаследовался от класса из чужой библиотеки, а в новой версии библиотеки в нём появился метод с тем же именем, что уже есть у тебя. В обычном коде нужен `override`.

```quiz
id: new-hides
type: output
prompt: Что выведет код?
code: |
  Animal pet = new Cat();
  Console.WriteLine(pet.Speak());

  class Animal
  {
      public virtual string Speak() => "...";
  }

  class Cat : Animal
  {
      public new string Speak() => "Мяу";
  }
answer: "..."
explain: |
  `new` не переопределяет, а скрывает метод. Вызов через переменную типа `Animal` выбирает метод `Animal`, и переопределения у объекта нет.
variants:
  - code: |
      Cat pet = new Cat();
      Console.WriteLine(pet.Speak());

      class Animal
      {
          public virtual string Speak() => "...";
      }

      class Cat : Animal
      {
          public new string Speak() => "Мяу";
      }
    answer: Мяу
    explain: |
      Переменная имеет тип `Cat`, поэтому компилятор выбирает метод `Cat`, который скрыл базовый.
  - code: |
      Animal pet = new Cat();
      Console.WriteLine(pet.Speak());

      class Animal
      {
          public string Speak() => "...";
      }

      class Cat : Animal
      {
          public new string Speak() => "Мяу";
      }
    answer: "..."
    explain: |
      Метод `Animal.Speak` не виртуальный. Невиртуальный вызов определяется типом переменной — `Animal`.
```

::::

::::part Абстрактные классы и методы

Вернёмся к фигурам. В примере выше `Shape.Area()` возвращал 0. Но какая площадь у «фигуры вообще»? Разумного ответа нет. 0 — это заглушка, и если наследник забудет переопределить `Area`, программа молча будет считать неверно.

Лучше сказать прямо: «у базового класса этого метода нет, каждый наследник **обязан** написать свой». Для этого метод объявляют **`abstract`** и не пишут ему тело:

```csharp
var circle = new Circle { Radius = 1 };
Console.WriteLine(circle.Describe());  // Площадь 3.14
var s = new Shape();                   // ошибка: объект абстрактного класса создать нельзя

abstract class Shape
{
    public abstract double Area();  // нет тела: каждая фигура считает по-своему

    public string Describe() => $"Площадь {Area():F2}";  // обычный метод вызывает абстрактный
}

class Circle : Shape
{
    public double Radius { get; init; }
    public override double Area() => Math.PI * Radius * Radius;
}
```

Правила:

- Если в классе есть хотя бы один абстрактный метод, сам класс тоже нужно объявить `abstract`.
- **Объект абстрактного класса создать нельзя.** `new Shape()` — ошибка: у такого объекта не было бы метода `Area`. Создают объекты наследников.
- В абстрактном классе могут быть и обычные методы, поля, конструкторы. Это общая основа для наследников.
- Наследник обязан переопределить все абстрактные методы. Если он этого не сделал, он сам должен быть `abstract`, иначе код не скомпилируется.

Метод `Describe` выше показывает частый приём: общий порядок действий написан в базовом классе, а один конкретный шаг (`Area`) каждый наследник делает по-своему. Такой приём называют «шаблонным методом».

```quiz
id: abstract-new
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  Shape shape = new Shape();
  Console.WriteLine(shape.Area());

  abstract class Shape
  {
      public abstract double Area();
  }
answer: 1
explain: |
  Объект абстрактного класса создать нельзя: у `Area` нет реализации. Создают наследника, который её дал, и кладут его в переменную типа `Shape`.
variants:
  - code: |
      Shape shape = new Square();
      Console.WriteLine(shape.Area());

      abstract class Shape
      {
          public abstract double Area();
      }

      class Square : Shape
      {
      }
    answer: [6, 9]
    explain: |
      `Square` не абстрактный, но не реализовал абстрактный метод `Area`. Нужно `public override double Area() => ...` или объявить `Square` абстрактным.
```

::::

::::part Перегрузка и переопределение

Два похожих слова, которые постоянно путают.

**Перегрузка** (overload) — несколько методов с **одним именем**, но **разными параметрами**. Например, `Print(int)` и `Print(string)`. Это разные методы, просто с одинаковым именем.

**Переопределение** (override) — наследник пишет **свою версию того же самого** метода базового класса, с теми же параметрами.

Главная разница — **когда** выбирается вызываемый метод:

- перегрузку выбирает **компилятор**, по объявленным типам аргументов;
- переопределение выбирается **во время работы программы**, по настоящему типу объекта.

| | Перегрузка | Переопределение |
|---|---|---|
| Что это | методы с одним именем и разными параметрами | новая версия того же метода в наследнике |
| Где | в одном классе (или в иерархии) | только в наследнике |
| Когда выбирается | при компиляции, по типам аргументов | во время работы, по типу объекта |
| Ключевые слова | не нужны | `virtual` / `abstract` и `override` |

Из этого следует ловушка: перегрузка смотрит на **тип переменной**, а не на то, что в ней лежит.

```csharp
Animal pet = new Dog();
Keeper.Feed(pet);  // животное

static class Keeper
{
    public static void Feed(Animal a) => Console.WriteLine("животное");
    public static void Feed(Dog d) => Console.WriteLine("собака");
}
```

В `pet` лежит собака, но переменная объявлена как `Animal`. Компилятор выбирает перегрузку ещё до запуска программы и видит только `Animal`. Поэтому вызывается `Feed(Animal)`.

**`sealed override`** — переопределить метод и запретить переопределять его дальше. Наследники этого наследника получат эту версию и заменить её уже не смогут.

```quiz
id: overload-vs-override
type: output
prompt: Что выведет код?
code: |
  Animal pet = new Dog();
  Keeper.Feed(pet);

  static class Keeper
  {
      public static void Feed(Animal a) => Console.WriteLine("животное");
      public static void Feed(Dog d) => Console.WriteLine("собака");
  }

  class Animal { }
  class Dog : Animal { }
answer: животное
explain: |
  Перегрузка выбирается при компиляции по типу переменной. `pet` объявлена как `Animal`, поэтому вызывается `Feed(Animal)`, хотя объект — собака.
variants:
  - code: |
      var pet = new Dog();
      Keeper.Feed(pet);

      static class Keeper
      {
          public static void Feed(Animal a) => Console.WriteLine("животное");
          public static void Feed(Dog d) => Console.WriteLine("собака");
      }

      class Animal { }
      class Dog : Animal { }
    answer: собака
    explain: |
      `var` вывел тип `Dog`. Для аргумента типа `Dog` точное совпадение — `Feed(Dog)`.
```

:::level middle

**Как работает виртуальный вызов.** У каждого класса есть таблица виртуальных методов (vtable): по строке на каждый виртуальный метод, в строке — адрес его кода. Когда наследник пишет `override`, он записывает в свою таблицу адрес своей версии. Когда пишет `new`, в таблице появляется новая строка, а старая остаётся. При вызове виртуального метода (инструкция `callvirt` в промежуточном коде IL) .NET смотрит, какого типа объект, берёт таблицу этого типа и вызывает метод по адресу из нужной строки. Поэтому выбор и происходит во время работы.

Такой вызов чуть медленнее прямого и мешает JIT-компилятору встроить код метода прямо в место вызова. Если класс `sealed` или JIT точно знает тип объекта, он заменяет виртуальный вызов прямым. Это называется девиртуализацией.

**Более конкретный тип результата** (C# 9). Переопределение может возвращать более конкретный тип, чем метод базового класса. Если в базовом классе `public virtual Animal Clone()`, наследник может написать `public override Dog Clone()`.

```quiz
id: vtable
type: choice
level: middle
prompt: Почему версия виртуального метода выбирается во время выполнения, а не при компиляции?
options:
  - "Вызов идёт через таблицу виртуальных методов настоящего типа объекта, а он известен только при выполнении"
  - "Компилятор не умеет выбирать методы"
  - "Все методы в C# вызываются через рефлексию"
  - "Это делается при компиляции, а не при выполнении"
answer: 0
explain: |
  Компилятор знает только тип переменной. Настоящий тип объекта, а значит и нужный слот в его таблице, известен только когда код выполняется.
```

:::

::::

::::practice

```quiz
id: shapes-task
type: code
lang: csharp
prompt: |
  Допишите классы: `Rectangle` и `Circle` переопределяют абстрактный метод `Area`. Метод `Total` уже написан и считает сумму площадей, ничего не зная о конкретных фигурах.
starter: |
  public abstract class Shape
  {
      public abstract double Area();

      public static double Total(Shape[] shapes)
      {
          double sum = 0;
          foreach (var shape in shapes)
              sum += shape.Area();
          return sum;
      }
  }

  public class Rectangle : Shape
  {
      public double Width { get; init; }
      public double Height { get; init; }

      public override double Area()
      {
      }
  }

  public class Circle : Shape
  {
      public double Radius { get; init; }

      public override double Area()
      {
      }
  }
tests: |
  Assert.Equal(6.0, new Rectangle { Width = 2, Height = 3 }.Area());
  Assert.Equal(Math.PI * 4, new Circle { Radius = 2 }.Area());
  Shape[] shapes = { new Rectangle { Width = 1, Height = 1 }, new Rectangle { Width = 2, Height = 2 } };
  Assert.Equal(5.0, Shape.Total(shapes));
solution: |
  public abstract class Shape
  {
      public abstract double Area();

      public static double Total(Shape[] shapes)
      {
          double sum = 0;
          foreach (var shape in shapes)
              sum += shape.Area();
          return sum;
      }
  }

  public class Rectangle : Shape
  {
      public double Width { get; init; }
      public double Height { get; init; }

      public override double Area() => Width * Height;
  }

  public class Circle : Shape
  {
      public double Radius { get; init; }

      public override double Area() => Math.PI * Radius * Radius;
  }
explain: |
  `Total` вызывает `Area()` через базовый тип, а выполняется версия конкретной фигуры. Новая фигура не потребует менять `Total`.
variants:
  - prompt: |
      Допишите классы: `Dog` и `Cat` переопределяют виртуальный метод `Speak` («Гав» и «Мяу»), а `Chorus` склеивает голоса всех животных через пробел — он уже написан.
    starter: |
      public class Animal
      {
          public virtual string Speak() => "...";

          public static string Chorus(Animal[] animals)
          {
              var voices = new string[animals.Length];
              for (int i = 0; i < animals.Length; i++)
                  voices[i] = animals[i].Speak();
              return string.Join(" ", voices);
          }
      }

      public class Dog : Animal
      {
          public override string Speak()
          {
          }
      }

      public class Cat : Animal
      {
          public override string Speak()
          {
          }
      }
    tests: |
      Assert.Equal("Гав", new Dog().Speak());
      Animal[] animals = { new Cat(), new Dog(), new Animal() };
      Assert.Equal("Мяу Гав ...", Animal.Chorus(animals));
    solution: |
      public class Animal
      {
          public virtual string Speak() => "...";

          public static string Chorus(Animal[] animals)
          {
              var voices = new string[animals.Length];
              for (int i = 0; i < animals.Length; i++)
                  voices[i] = animals[i].Speak();
              return string.Join(" ", voices);
          }
      }

      public class Dog : Animal
      {
          public override string Speak() => "Гав";
      }

      public class Cat : Animal
      {
          public override string Speak() => "Мяу";
      }
    explain: |
      Через массив `Animal[]` вызывается версия настоящего типа каждого объекта, а для простого `Animal` — базовая.
```

```quiz
id: override-fill
type: fill
prompt: Вставьте ключевое слово, чтобы метод наследника переопределял виртуальный метод базового класса.
code: |
  public ___ string ToString() => $"Заказ {Id}";
answer: override
explain: |
  `ToString` виртуальный в `object`. `override` заменяет реализацию, и её увидит любой код, даже работающий с объектом как с `object`.
```

::::

::::traps

- **Виртуальный метод выбирается по типу объекта**, невиртуальный и скрытый через `new` — по типу переменной.
- **`new` не переопределяет:** через базовую переменную вызовется базовая версия.
- **Перегрузка выбирается при компиляции по объявленным типам**, переопределение — при выполнении.
- **Объект абстрактного класса создать нельзя**, а наследник обязан реализовать все абстрактные члены.
- **Переопределить можно только `virtual`, `abstract` или `override` член.**
- **`base.Method()` внутри override** вызывает базовую реализацию.

::::

::::summary

```quiz
id: polymorphism-recall
type: recall
prompt: Расскажите, как работает полиморфизм в C#, чем override отличается от new и перегрузка от переопределения.
answer: |
  **Полиморфизм** — один вызов ведёт себя по-разному в зависимости от настоящего типа объекта. Базовый класс объявляет `virtual` (или `abstract`) метод, наследник даёт `override`. Вызов через переменную базового типа выполняет версию настоящего типа — позднее связывание через таблицу виртуальных методов.
  **`new`** не переопределяет, а скрывает метод: через переменную базового типа вызовется базовая версия, выбор делается по типу переменной при компиляции.
  **`abstract`** метод не имеет тела; класс с ним абстрактный, его объект создать нельзя, наследник обязан реализовать. Абстрактный класс может содержать обычные члены.
  **Перегрузка** — одно имя, разные параметры, выбор при компиляции по объявленным типам аргументов. **Переопределение** — новая реализация того же метода в наследнике, выбор при выполнении по типу объекта.
```

::::

::::test

```quiz
id: test-late-binding
type: choice
part: "virtual и override"
prompt: По чему выбирается реализация виртуального метода при вызове?
options:
  - "По настоящему типу объекта во время выполнения"
  - "По типу переменной при компиляции"
  - "По имени файла, где объявлен класс"
  - "Всегда базовая реализация"
answer: 0
explain: |
  Это и есть позднее связывание: вызов уходит в версию того типа, которым объект является на самом деле.
```

```quiz
id: test-override-only-virtual
type: find-bug
part: "virtual и override"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  class Base
  {
      public string Name() => "base";
  }

  class Derived : Base
  {
      public override string Name() => "derived";
  }
answer: [3, 8]
explain: |
  Переопределить можно только `virtual`, `abstract` или `override` метод. `Base.Name` — обычный метод.
```

```quiz
id: test-tostring-override
type: output
part: "virtual и override"
prompt: Что выведет код?
code: |
  object item = new Product { Name = "Чай" };
  Console.WriteLine(item.ToString());

  class Product
  {
      public string Name { get; set; } = "";
      public override string ToString() => $"Товар: {Name}";
  }
answer: "Товар: Чай"
explain: |
  `ToString` виртуальный в `object`. Даже через переменную типа `object` вызывается переопределение `Product`.
```

```quiz
id: test-new-vs-override
type: output
part: "new: сокрытие метода"
prompt: Что выведет код? `Console.Write` печатает без перевода строки.
code: |
  Base b = new Derived();
  Console.Write(b.A());
  Console.Write(b.B());

  class Base
  {
      public virtual string A() => "1";
      public virtual string B() => "1";
  }

  class Derived : Base
  {
      public override string A() => "2";
      public new string B() => "2";
  }
answer: "21"
explain: |
  `A` переопределён — вызывается версия `Derived`. `B` скрыт через `new` — через переменную `Base` вызывается версия `Base`.
```

```quiz
id: test-new-keyword-meaning
type: choice
part: "new: сокрытие метода"
prompt: Что означает `new` перед методом наследника?
options:
  - "Метод скрывает одноимённый метод базового класса, не переопределяя его"
  - "Метод создаёт новый объект"
  - "Метод переопределяет виртуальный метод"
  - "Метод можно вызвать только у новых объектов"
answer: 0
explain: |
  `new` подтверждает, что совпадение имени намеренное и это отдельный метод. Полиморфизма через базовый тип не будет.
```

```quiz
id: test-new-via-derived
type: output
part: "new: сокрытие метода"
prompt: Что выведет код?
code: |
  var d = new Derived();
  Base b = d;
  Console.WriteLine(d.Who() + b.Who());

  class Base { public string Who() => "B"; }
  class Derived : Base { public new string Who() => "D"; }
answer: DB
explain: |
  Один объект, но для невиртуального и скрытого метода выбор идёт по типу переменной: `d` — `Derived`, `b` — `Base`.
```

```quiz
id: test-abstract-body
type: choice
part: "Абстрактные классы и методы"
prompt: Что верно для абстрактного класса?
options:
  - "Нельзя создать его объект, но он может содержать обычные методы, поля и конструкторы"
  - "Все его методы абстрактные"
  - "У него не может быть конструктора"
  - "От него нельзя наследоваться"
answer: 0
explain: |
  Абстрактный класс — частично готовый каркас: общая логика плюс абстрактные шаги для наследников.
```

```quiz
id: test-abstract-must-override
type: choice
part: "Абстрактные классы и методы"
prompt: Что должен сделать неабстрактный наследник абстрактного класса?
options:
  - "Реализовать все абстрактные члены через override"
  - "Ничего, это необязательно"
  - "Объявить конструктор без параметров"
  - "Переопределить все методы базового класса"
answer: 0
explain: |
  Иначе у объекта остался бы метод без реализации. Альтернатива — сделать наследника тоже абстрактным.
```

```quiz
id: test-template-method
type: output
part: "Абстрактные классы и методы"
prompt: Что выведет код?
code: |
  Greeter g = new RussianGreeter();
  Console.WriteLine(g.Greet("Анна"));

  abstract class Greeter
  {
      protected abstract string Hello();
      public string Greet(string name) => $"{Hello()}, {name}!";
  }

  class RussianGreeter : Greeter
  {
      protected override string Hello() => "Привет";
  }
answer: Привет, Анна!
explain: |
  Общий метод `Greet` в базовом классе вызывает абстрактный шаг `Hello`, а реализация берётся из наследника.
```

```quiz
id: test-overload-compile-time
type: choice
part: "Перегрузка и переопределение"
prompt: Когда выбирается перегрузка метода?
options:
  - "При компиляции, по объявленным типам аргументов"
  - "Во время выполнения, по настоящим типам объектов"
  - "Случайно"
  - "По порядку объявления методов"
answer: 0
explain: |
  В отличие от переопределения, перегрузка — решение компилятора. Поэтому `Feed(Animal)` выберется для переменной `Animal`, даже если в ней собака.
```

```quiz
id: test-sealed-override
type: choice
part: "Перегрузка и переопределение"
prompt: Что делает `sealed override`?
options:
  - "Переопределяет метод и запрещает переопределять его дальше в наследниках"
  - "Запрещает создавать объекты класса"
  - "Делает метод статическим"
  - "Скрывает метод базового класса"
answer: 0
explain: |
  Наследники этого класса получат эту версию метода и не смогут её заменить.
```

```quiz
id: test-overload-mixed
type: output
part: "Перегрузка и переопределение"
prompt: Что выведет код?
code: |
  Shape s = new Circle();
  Console.WriteLine(Info.Describe(s) + " " + s.Name());

  static class Info
  {
      public static string Describe(Shape x) => "фигура";
      public static string Describe(Circle x) => "круг";
  }

  class Shape { public virtual string Name() => "shape"; }
  class Circle : Shape { public override string Name() => "circle"; }
answer: фигура circle
explain: |
  Перегрузку `Describe` выбрал компилятор по типу переменной `Shape`. Виртуальный `Name` выбран при выполнении по типу объекта `Circle`.
```

```quiz
id: test-covariant-return
type: choice
part: "Перегрузка и переопределение"
level: middle
prompt: Что разрешают ковариантные типы результата (C# 9)?
options:
  - "Переопределению возвращать более конкретный тип, чем базовый метод"
  - "Перегружать методы по типу результата"
  - "Возвращать несколько значений"
  - "Переопределять невиртуальные методы"
answer: 0
explain: |
  Например, `virtual Animal Clone()` можно переопределить как `override Dog Clone()`, и вызывающему коду с `Dog` не нужно приведение.
```

::::
