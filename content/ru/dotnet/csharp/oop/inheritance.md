---
id: csharp.oop.inheritance
title: Наследование
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 6
requires: [csharp.oop.static]
quickCheck: [ctor-order, base-ctor-missing, init-order-full, upcast-access]
testMinutes: 6
---

::::warmup

```quiz
id: ctor-order
type: output
prompt: Что выведет код? `Console.Write` печатает без перевода строки.
code: |
  var dog = new Dog();

  class Animal
  {
      public Animal() => Console.Write("A");
  }

  class Dog : Animal
  {
      public Dog() => Console.Write("D");
  }
answer: AD
explain: |
  Конструктор базового класса всегда выполняется раньше конструктора наследника: сначала строится «животное», потом достраивается «собака».
variants:
  - code: |
      var puppy = new Puppy();

      class Animal
      {
          public Animal() => Console.Write("A");
      }

      class Dog : Animal
      {
          public Dog() => Console.Write("D");
      }

      class Puppy : Dog
      {
          public Puppy() => Console.Write("P");
      }
    answer: ADP
    explain: |
      Конструкторы выполняются от самого базового класса к самому производному: `Animal`, `Dog`, `Puppy`.
```

::::

::::part Наследование и base

Допустим, в программе есть сотрудники и менеджеры. У менеджера всё то же, что у любого сотрудника — имя, зарплата, описание, — плюс премия. Копировать весь код сотрудника в класс менеджера плохо: исправишь ошибку в одном месте и забудешь в другом.

**Наследование** решает эту задачу: новый класс строится на основе существующего. Он автоматически получает всё, что есть в исходном классе, и добавляет своё.

- Исходный класс называют **базовым** (или родительским).
- Новый класс — **наследником** (или производным).

Наследование записывается через двоеточие: `class Manager : Employee` читается как «менеджер — наследник сотрудника».

```csharp
var boss = new Manager { Name = "Ольга", Salary = 200_000, Bonus = 50_000 };
Console.WriteLine(boss.Describe());  // метод из Employee
Console.WriteLine(boss.TotalPay());  // 250000

class Employee
{
    public string Name { get; set; } = "";
    public decimal Salary { get; set; }

    public string Describe() => $"{Name}: {Salary}";
}

class Manager : Employee
{
    public decimal Bonus { get; set; }

    public decimal TotalPay() => Salary + Bonus;  // Salary взят из Employee
}
```

В классе `Manager` нет `Name`, `Salary` и `Describe`, но у объекта `boss` они есть: менеджер получил их от сотрудника. Сам `Manager` добавил только `Bonus` и `TotalPay`.

### Правила наследования

- **Базовый класс только один.** В C# нельзя унаследоваться сразу от двух классов. (От нескольких интерфейсов можно, о них отдельная тема.)
- **Всё наследуется от `object`.** Если базовый класс не указан, им становится `object`. Поэтому у любого объекта есть методы `ToString()`, `Equals()`, `GetHashCode()` и `GetType()`.
- **`private` не видно наследнику.** Закрытые поля базового класса есть в объекте наследника, но обращаться к ним может только код самого базового класса. Наследнику доступны `public`, `protected` и `internal` члены. Если поле нужно наследникам, но не всем остальным, его делают `protected`.
- **`base`** — способ обратиться к члену базового класса из наследника: `base.Describe()`.

```csharp
class Account
{
    private decimal _balance;
    protected string Owner = "";
}

class SavingsAccount : Account
{
    public void AddInterest()
    {
        Console.WriteLine(Owner);  // можно: protected
        _balance *= 1.05m;         // ошибка: private виден только в Account
    }
}
```

### Когда наследование уместно

Наследование выражает отношение **«является»**: менеджер является сотрудником. Если отношение **«имеет»** — у сотрудника есть адрес, — это не наследование, а поле: `public Address Address { get; set; }`.

```quiz
id: private-in-derived
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  class Account
  {
      private decimal _balance;
      protected string Owner = "";
  }

  class SavingsAccount : Account
  {
      public void AddInterest()
      {
          Console.WriteLine(Owner);
          _balance *= 1.05m;
      }
  }
answer: [3, 12]
explain: |
  `private`-поле есть в объекте наследника, но доступно только коду класса `Account`. `protected`-поле `Owner` наследник видит. Чтобы дать наследникам менять баланс, поле делают `protected` или добавляют `protected`-метод.
```

::::

::::part Конструкторы в иерархии

Конструкторы **не наследуются**: у наследника свои конструкторы. Но объект наследника содержит в себе и часть базового класса, и её тоже нужно подготовить. Поэтому при создании наследника **всегда сначала выполняется конструктор базового класса**, а потом — конструктор наследника. Объект строится от основания вверх.

Какой именно конструктор базового класса вызвать и что ему передать, указывают через **`: base(...)`**:

```csharp
class Employee
{
    public string Name { get; }

    public Employee(string name)
    {
        Name = name;
    }
}

class Manager : Employee
{
    public decimal Bonus { get; }

    public Manager(string name, decimal bonus) : base(name)
    {
        Bonus = bonus;
    }
}
```

При `new Manager("Ольга", 50_000)`:

1. `: base(name)` вызывает конструктор `Employee` с именем `"Ольга"`. Он задаёт `Name`.
2. Потом выполняется тело конструктора `Manager`. Оно задаёт `Bonus`.

### Если `: base(...)` не написан

Тогда вызывается конструктор базового класса **без параметров**. А если такого нет? Например, в `Employee` выше есть только конструктор с именем. Тогда код не скомпилируется:

```csharp
class Cat : Animal  // ошибка: Animal() без параметров не существует
{
}

class Animal
{
    public string Name { get; }
    public Animal(string name) => Name = name;
}
```

Чтобы исправить, наследник должен объявить свой конструктор и явно передать имя: `public Cat(string name) : base(name) { }`. Или в базовом классе должен появиться конструктор без параметров.

```quiz
id: base-ctor-missing
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  class Animal
  {
      public string Name { get; }
      public Animal(string name) => Name = name;
  }

  class Cat : Animal
  {
      public Cat()
      {
      }
  }
answer: [4, 9]
explain: |
  У `Animal` нет конструктора без параметров, а конструктор `Cat` неявно пытается его вызвать. Нужно `public Cat() : base("Кот")`.
variants:
  - code: |
      class Animal
      {
          public string Name { get; }
          public Animal(string name) => Name = name;
      }

      class Cat : Animal
      {
      }
    answer: [4, 7]
    explain: |
      Компилятор добавляет классу `Cat` конструктор без параметров, который вызывает `Animal()`. Такого конструктора нет — ошибка на объявлении класса.
```

::::

::::part Порядок инициализации

Когда выполняется `new Derived()`, а `Derived` — наследник `Base`, отрабатывают сразу несколько кусков кода. Их порядок спрашивают на собеседованиях часто, поэтому его стоит запомнить точно.

1. Статические поля и статический конструктор **наследника**.
2. Статические поля и статический конструктор **базового класса**.
3. Значения в объявлениях обычных полей **наследника**.
4. Значения в объявлениях обычных полей **базового класса**.
5. Тело конструктора **базового класса**.
6. Тело конструктора **наследника**.

Шаги 1–2 выполняются только один раз, при первом обращении к классу. При втором `new Derived()` будут только шаги 3–6.

Неожиданное здесь — шаги 3 и 4. **Поля наследника получают значения раньше, чем выполняется что-либо из базового класса.** Почему так: компилятор переносит значения полей в начало конструктора, перед вызовом `base(...)`. Получается, что конструктор наследника сначала заполняет свои поля, потом вызывает базовый конструктор, а потом выполняет своё тело.

Проверим на примере. Каждый шаг печатает свою цифру:

```csharp
new Derived();  // 013456

class Base
{
    static Base() => Console.Write("1");
    public Base() => Console.Write("5");
    private int _b = Log("4");
    protected static int Log(string s) { Console.Write(s); return 0; }
}

class Derived : Base
{
    static Derived() => Console.Write("0");
    public Derived() => Console.Write("6");
    private int _d = Log("3");
}
```

Что происходит по порядку:

1. `new Derived()` — первое обращение к `Derived`. Срабатывает его статический конструктор: «0».
2. Поле `_d` получает значение: вызывается `Log("3")`. `Log` объявлен в `Base`, и это первое обращение к `Base` — сначала срабатывает статический конструктор `Base`: «1». Потом сам `Log` печатает «3».
3. Вызывается конструктор `Base`. Сначала поле `_b`: «4». Потом тело конструктора `Base`: «5».
4. Тело конструктора `Derived`: «6».

### Виртуальный вызов в конструкторе

В следующей теме ты узнаешь, что наследник может **переопределить** метод базового класса. Если конструктор базового класса вызовет такой метод, выполнится версия наследника — **до** того, как выполнилось тело конструктора наследника. Поля, которые наследник задаёт в своём конструкторе, в этот момент ещё пустые. Поэтому переопределяемые методы из конструкторов не вызывают.

```quiz
id: init-order-full
type: output
prompt: Что выведет код? `Console.Write` печатает без перевода строки.
code: |
  new Derived();

  class Base
  {
      public Base() => Console.Write("B");
  }

  class Derived : Base
  {
      private int _x = Note();

      public Derived() => Console.Write("D");

      private static int Note()
      {
          Console.Write("F");
          return 1;
      }
  }
answer: FBD
explain: |
  Инициализаторы полей наследника выполняются первыми — до конструктора базового класса. Затем тело `Base`, затем тело `Derived`.
variants:
  - code: |
      new Derived();
      new Derived();

      class Base
      {
          static Base() => Console.Write("s");
          public Base() => Console.Write("B");
      }

      class Derived : Base
      {
          public Derived() => Console.Write("D");
      }
    answer: sBDBD
    explain: |
      Статический конструктор `Base` выполняется один раз, при первом создании. Обычные конструкторы — при каждом `new`, базовый первым.
```

::::

::::part Приведение в иерархии

Менеджер является сотрудником. Поэтому объект `Manager` можно положить в переменную типа `Employee`. Это называется **восходящим приведением** (от наследника вверх, к базовому классу). Оно происходит само и всегда безопасно:

```csharp
Employee person = new Manager("Ольга", 50_000);
Console.WriteLine(person.Name);   // можно: Name есть у Employee
Console.WriteLine(person.Bonus);  // ошибка компиляции
```

Объект в памяти остался менеджером, с премией. Но компилятор смотрит на **тип переменной**, а переменная объявлена как `Employee`. У `Employee` нет `Bonus`, поэтому обратиться к нему через эту переменную нельзя.

Чтобы добраться до `Bonus`, нужно **нисходящее приведение** — от базового класса вниз, к наследнику. Оно может не получиться (вдруг в переменной не менеджер), поэтому его делают с проверкой — через `is` или `as`, как в теме про приведение типов:

```csharp
if (person is Manager manager)
    Console.WriteLine(manager.Bonus);
```

Зачем вообще класть менеджера в переменную сотрудника? Так можно хранить всех вместе: в `List<Employee>` лежат и менеджеры, и разработчики, и общий код обрабатывает их одинаково. А как сделать, чтобы один и тот же метод вёл себя по-разному для разных наследников, — следующая тема, полиморфизм.

```quiz
id: upcast-access
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  Shape shape = new Circle { Radius = 2 };
  Console.WriteLine(shape.Name);
  Console.WriteLine(shape.Radius);

  class Shape
  {
      public string Name { get; set; } = "фигура";
  }

  class Circle : Shape
  {
      public double Radius { get; set; }
  }
answer: [1, 3]
explain: |
  Переменная имеет тип `Shape`, а у `Shape` нет `Radius`. Объект — круг, но компилятор знает только тип переменной. Нужно `if (shape is Circle circle) ... circle.Radius`.
```

:::level middle

**Почему с наследованием осторожничают.** Наследник сильно зависит от того, как устроен базовый класс. Поменяешь что-то в базовом классе — и могут сломаться все наследники. Эту проблему называют «хрупким базовым классом». Глубокие цепочки наследования к тому же трудно читать. Поэтому часто советуют **композицию вместо наследования**: объект не наследует другой, а хранит его в поле и поручает ему работу. Общее поведение описывают интерфейсами. Подробнее — в теме про принципы ООП.

**Принцип подстановки Лисков (LSP).** Наследник должен работать везде, где ожидается базовый класс, и не ломать ожиданий. Классический плохой пример — `Square : Rectangle`. Код, рассчитанный на прямоугольник, ставит ширину 5 и высоту 2 и ждёт площадь 10. Но квадрат при смене одной стороны меняет и другую, и площадь получается 4. Квадрат формально «является» прямоугольником, а вести себя как прямоугольник не может. Это буква L из SOLID.

```quiz
id: lsp-square
type: choice
level: middle
prompt: |
  Почему наследование `Square : Rectangle` с изменяемыми Width и Height считают ошибкой проектирования?
options:
  - "Квадрат не может вести себя как прямоугольник: при смене одной стороны меняется и другая, код для прямоугольников ломается"
  - "Квадрат нельзя унаследовать, потому что у него меньше свойств"
  - "Компилятор запрещает такое наследование"
  - "Площадь квадрата вычисляется иначе"
answer: 0
explain: |
  Нарушен принцип подстановки Лисков: наследник не выполняет ожидания базового типа. Отношение «является» верно в геометрии, но не для поведения изменяемых объектов.
```

:::

::::

::::practice

```quiz
id: manager-task
type: code
lang: csharp
prompt: |
  Допишите классы: конструктор `Manager` передаёт имя и оклад в конструктор `Employee` и запоминает премию, а `TotalPay` возвращает оклад плюс премию.
starter: |
  public class Employee
  {
      public string Name { get; }
      public decimal Salary { get; }

      public Employee(string name, decimal salary)
      {
          Name = name;
          Salary = salary;
      }
  }

  public class Manager : Employee
  {
      public decimal Bonus { get; }

      public Manager(string name, decimal salary, decimal bonus) : base(name, salary)
      {
      }

      public decimal TotalPay()
      {
      }
  }
tests: |
  var boss = new Manager("Ольга", 200m, 50m);
  Assert.Equal("Ольга", boss.Name);
  Assert.Equal(50m, boss.Bonus);
  Assert.Equal(250m, boss.TotalPay());
  Employee asEmployee = boss;
  Assert.Equal(200m, asEmployee.Salary);
solution: |
  public class Employee
  {
      public string Name { get; }
      public decimal Salary { get; }

      public Employee(string name, decimal salary)
      {
          Name = name;
          Salary = salary;
      }
  }

  public class Manager : Employee
  {
      public decimal Bonus { get; }

      public Manager(string name, decimal salary, decimal bonus) : base(name, salary)
      {
          Bonus = bonus;
      }

      public decimal TotalPay() => Salary + Bonus;
  }
explain: |
  `: base(name, salary)` заполняет унаследованные свойства, тело конструктора — своё. `Salary` унаследован и доступен в методе наследника.
variants:
  - prompt: |
      Допишите класс `Cat`: его конструктор передаёт имя в `Animal`, а метод `Describe` возвращает строку вида «Кот Барсик» — слово «Кот», пробел и имя из базового класса.
    starter: |
      public class Animal
      {
          protected string Name { get; }

          public Animal(string name)
          {
              Name = name;
          }
      }

      public class Cat : Animal
      {
          public Cat(string name) : base(name)
          {
          }

          public string Describe()
          {
          }
      }
    tests: |
      Assert.Equal("Кот Барсик", new Cat("Барсик").Describe());
      Assert.Equal("Кот Мурка", new Cat("Мурка").Describe());
    solution: |
      public class Animal
      {
          protected string Name { get; }

          public Animal(string name)
          {
              Name = name;
          }
      }

      public class Cat : Animal
      {
          public Cat(string name) : base(name)
          {
          }

          public string Describe() => $"Кот {Name}";
      }
    explain: |
      `protected`-свойство `Name` доступно наследнику, хотя снаружи его не видно.
```

```quiz
id: base-call-fill
type: fill
prompt: Вставьте вызов конструктора базового класса с параметром `name`.
code: |
  public Dog(string name) ___
  {
  }
answer: ": base(name)"
explain: |
  `: base(name)` выбирает конструктор базового класса и выполняется до тела конструктора наследника.
```

::::

::::traps

- **Конструктор базового класса выполняется первым.**
- **Нет конструктора без параметров в базовом классе — наследник обязан вызвать `base(...)`.**
- **Инициализаторы полей наследника выполняются раньше конструктора базового класса.**
- **Статические конструкторы: сначала наследника, потом базового** — при первом обращении.
- **`private` члены базового класса наследнику недоступны**, `protected` — доступны.
- **Через переменную базового типа видны только члены базового типа.**
- **Виртуальный вызов в конструкторе** видит недостроенный объект наследника.

::::

::::summary

```quiz
id: inheritance-recall
type: recall
prompt: |
  Расскажите о наследовании в C#: что наследуется, как работают конструкторы и в каком порядке инициализируется объект.
answer: |
  Класс наследует один базовый класс (по умолчанию `object`) и получает его члены; `private` есть в объекте, но наследнику недоступен, `protected` доступен. `base` обращается к членам базового класса. Наследование выражает «является».
  Конструкторы не наследуются. Сначала выполняется конструктор базового класса, выбранный через `: base(...)`; без него — конструктор без параметров, и если его нет, это ошибка компиляции.
  Порядок при `new Derived()`: статика наследника, статика базового (только при первом обращении), инициализаторы полей наследника, инициализаторы полей базового, тело конструктора базового, тело конструктора наследника. Виртуальный метод, вызванный из конструктора базового класса, видит недостроенный объект наследника.
  Восходящее приведение неявное, через переменную базового типа доступны только его члены; вниз — через `is`/`as`.
```

::::

::::test

```quiz
id: test-single-base
type: choice
part: "Наследование и base"
prompt: Сколько базовых классов может быть у класса в C#?
options:
  - "Один"
  - "Сколько угодно"
  - "Два"
  - "Ни одного: наследование только от интерфейсов"
answer: 0
explain: |
  Множественное наследование классов в C# запрещено. Реализовать можно сколько угодно интерфейсов.
```

```quiz
id: test-object-base
type: choice
part: "Наследование и base"
prompt: От какого класса наследуется класс, если базовый не указан?
options:
  - "System.Object"
  - "Ни от какого"
  - "System.ValueType"
  - "System.Class"
answer: 0
explain: |
  Все классы в итоге наследуют `object`. Поэтому у любого объекта есть `ToString`, `Equals`, `GetHashCode` и `GetType`.
```

```quiz
id: test-base-method
type: output
part: "Наследование и base"
prompt: Что выведет код?
code: |
  var m = new Manager { Name = "Ольга" };
  Console.WriteLine(m.Title());

  class Employee
  {
      public string Name { get; set; } = "";
      public string Title() => $"сотрудник {Name}";
  }

  class Manager : Employee
  {
  }
answer: сотрудник Ольга
explain: |
  `Manager` ничего не добавил и не изменил, метод `Title` унаследован от `Employee`.
```

```quiz
id: test-ctor-not-inherited
type: choice
part: "Конструкторы в иерархии"
prompt: Наследуются ли конструкторы базового класса?
options:
  - "Нет, у наследника свои конструкторы, а базовый вызывается через base"
  - "Да, все"
  - "Только публичные"
  - "Только конструктор без параметров"
answer: 0
explain: |
  Если наследнику нужен конструктор с теми же параметрами, его объявляют и передают аргументы в `base(...)`.
```

```quiz
id: test-base-args
type: output
part: "Конструкторы в иерархии"
prompt: Что выведет код?
code: |
  var cat = new Cat();
  Console.WriteLine(cat.Name);

  class Animal
  {
      public string Name { get; }
      public Animal(string name) => Name = name;
  }

  class Cat : Animal
  {
      public Cat() : base("Мурка") { }
  }
answer: Мурка
explain: |
  Конструктор `Cat` передал имя в конструктор базового класса.
```

```quiz
id: test-three-levels
type: output
part: "Конструкторы в иерархии"
prompt: Что выведет код? `Console.Write` печатает без перевода строки.
code: |
  new C();

  class A { public A() => Console.Write("a"); }
  class B : A { public B() => Console.Write("b"); }
  class C : B { public C() => Console.Write("c"); }
answer: abc
explain: |
  Конструкторы выполняются от корня иерархии к листу.
```

```quiz
id: test-field-before-base
type: choice
part: "Порядок инициализации"
prompt: |
  Что выполняется раньше при `new Derived()`: инициализаторы полей наследника или тело конструктора базового класса?
options:
  - "Инициализаторы полей наследника"
  - "Тело конструктора базового класса"
  - "Одновременно"
  - "Зависит от порядка объявления классов"
answer: 0
explain: |
  Компилятор вставляет инициализаторы полей в начало конструктора наследника, перед вызовом `base(...)`.
```

```quiz
id: test-static-order
type: output
part: "Порядок инициализации"
prompt: Что выведет код? `Console.Write` печатает без перевода строки.
code: |
  new Derived();

  class Base
  {
      static Base() => Console.Write("1");
      public Base() => Console.Write("3");
  }

  class Derived : Base
  {
      static Derived() => Console.Write("0");
      public Derived() => Console.Write("4");
  }
answer: "0134"
explain: |
  Первым — статический конструктор `Derived`: обращение идёт к нему. Конструктор `Derived` вызывает `Base()` — первое обращение к `Base`, его статический конструктор. Затем тела конструкторов: базовый, потом наследник.
```

```quiz
id: test-virtual-in-ctor
type: choice
part: "Порядок инициализации"
prompt: Почему не стоит вызывать виртуальные методы в конструкторе базового класса?
options:
  - "Выполнится версия наследника, когда его конструктор ещё не отработал"
  - "Это ошибка компиляции"
  - "Всегда вызовется версия базового класса"
  - "Виртуальные методы в конструкторах работают медленно"
answer: 0
explain: |
  Объект уже имеет тип наследника, поэтому вызов уходит в переопределённый метод, а поля, задаваемые в теле конструктора наследника, ещё пустые.
```

```quiz
id: test-upcast-implicit
type: choice
part: "Приведение в иерархии"
prompt: Какое приведение неявное и всегда безопасное?
options:
  - "От наследника к базовому классу"
  - "От базового класса к наследнику"
  - "Между двумя наследниками одного класса"
  - "От object к любому классу"
answer: 0
explain: |
  Наследник — это частный случай базового класса. Обратное направление проверяется во время выполнения.
```

```quiz
id: test-downcast-is
type: output
part: "Приведение в иерархии"
prompt: Что выведет код?
code: |
  Employee person = new Developer { Language = "C#" };
  Console.WriteLine(person is Developer d ? d.Language : "нет");

  class Employee { }
  class Developer : Employee { public string Language { get; set; } = ""; }
answer: C#
explain: |
  Объект — `Developer`, проверка `is` проходит, и через `d` доступно его свойство.
variants:
  - code: |
      Employee person = new Employee();
      Console.WriteLine(person is Developer d ? d.Language : "нет");

      class Employee { }
      class Developer : Employee { public string Language { get; set; } = ""; }
    answer: нет
    explain: |
      Объект — просто `Employee`, а не `Developer`, проверка `is` не проходит.
```

```quiz
id: test-composition
type: choice
part: "Приведение в иерархии"
level: middle
prompt: Что означает совет «композиция вместо наследования»?
options:
  - "Объект содержит другой объект и делегирует ему работу, вместо того чтобы наследовать его"
  - "Никогда не использовать классы"
  - "Объединять несколько классов в один файл"
  - "Наследоваться сразу от нескольких классов"
answer: 0
explain: |
  Композиция даёт более слабую связь: внутренний объект можно заменить, а изменение его устройства не ломает внешний класс.
```

::::
