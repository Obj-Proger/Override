---
id: csharp.exceptions.disposable
title: IDisposable и using
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 2
requires: [csharp.exceptions.exceptions]
quickCheck: [using-order, using-exception, using-declaration, dispose-twice]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-using
type: output
prompt: Что выведет код?
code: |
  using (var r = new Resource("A"))
  {
      Console.Write("работа ");
  }
  Console.Write("после");

  public class Resource(string name) : IDisposable
  {
      public void Dispose() => Console.Write($"закрыт {name} ");
  }
answer: "работа закрыт A после"
explain: |
  `using` вызывает `Dispose` сразу при выходе из блока — до кода, который идёт после него.
variants:
  - code: |
      var r = new Resource("A");
      Console.Write("работа ");
      Console.Write("после");

      public class Resource(string name) : IDisposable
      {
          public void Dispose() => Console.Write($"закрыт {name} ");
      }
    answer: "работа после"
    explain: |
      Без `using` и без явного вызова `Dispose` никто его не вызовет: сборщик мусора о `Dispose` ничего не знает. Ресурс останется открытым.
```

::::

::::part Ресурсы и интерфейс IDisposable

Сборщик мусора освобождает **память** объектов, на которые больше нет ссылок. Но многие объекты держат не только память:

- открытый файл — дескриптор в операционной системе;
- соединение с базой данных — место в пуле соединений и сессия на сервере;
- сетевой сокет, блокировка, таймер, окно.

Такие вещи называют **неуправляемыми ресурсами**: среда .NET ими не управляет, и сборщик мусора их сам не закроет — или закроет очень нескоро, когда решит собрать объект. А пока файл открыт, его нельзя удалить или открыть другой программе; пока соединение не возвращено, пул может закончиться, и приложение встанет.

Поэтому классы, которые держат ресурсы, реализуют интерфейс `IDisposable`:

```csharp
public interface IDisposable
{
    void Dispose();
}
```

`Dispose()` означает «освободи ресурс прямо сейчас». Его должен вызвать **тот, кто создал объект**, когда объект больше не нужен. Если в классе есть `Dispose`, считайте, что вызывать его обязательно.

```csharp
var reader = new StreamReader("data.txt");
string text = reader.ReadToEnd();
reader.Dispose();  // файл закрыт
```

Знакомые классы с `IDisposable`: `FileStream`, `StreamReader`, `StreamWriter`, `HttpClient`, соединения и команды баз данных (`NpgsqlConnection`), `Timer`, `CancellationTokenSource`, `SemaphoreSlim`.

У кода выше есть проблема: если `ReadToEnd` бросит исключение, до `Dispose` дело не дойдёт, и файл останется открытым. Надёжно — через `try/finally`:

```csharp
var reader = new StreamReader("data.txt");
try
{
    string text = reader.ReadToEnd();
}
finally
{
    reader.Dispose();  // выполнится и при исключении
}
```

Писать так каждый раз утомительно, поэтому в C# есть инструкция `using`.

```quiz
id: gc-vs-dispose
type: choice
prompt: Почему для открытого файла нельзя просто положиться на сборщик мусора?
options:
  - "Сборщик освобождает память и не знает, когда нужно закрыть файл; он может собрать объект очень нескоро"
  - "Сборщик мусора не работает с объектами классов"
  - "Сборщик мусора удаляет сам файл с диска"
  - "Файл закрывается только при завершении программы, и Dispose это не меняет"
answer: 0
explain: |
  Сборщик запускается, когда ему нужна память, а не когда ресурс перестал быть нужен. Всё это время файл остаётся открытым. `Dispose` закрывает его сразу.
variants:
  - prompt: Приложение открывает соединения с базой и не вызывает для них Dispose. Что вероятнее всего случится под нагрузкой?
    options:
      - "Соединения в пуле закончатся, и новые запросы будут ждать или падать с ошибкой"
      - "Ничего: сборщик мусора сразу закроет каждое соединение"
      - "Соединения закроются автоматически при выходе из метода"
      - "База данных сама удалит лишние соединения через секунду"
    answer: 0
    explain: |
      Пока соединение не возвращено через `Dispose`, оно занято. Сборщик мусора соберёт объекты когда-нибудь потом, а пул заканчивается раньше.
```

```quiz
id: who-disposes
type: choice
prompt: Метод создаёт StreamWriter, пишет в него несколько строк и больше его не использует. Кто должен вызвать Dispose?
options:
  - "Этот же метод, когда закончил писать"
  - "Сборщик мусора, когда соберёт объект"
  - "Операционная система при завершении программы"
  - "Никто: у StreamWriter Dispose необязателен"
answer: 0
explain: |
  `Dispose` вызывает тот, кто создал объект и знает, когда он больше не нужен. Иначе файл может остаться открытым, а часть данных — не записанной из буфера.
```

::::

::::part Инструкция using

`using` вызывает `Dispose` при выходе из блока — как обычном, так и через исключение, `return` или `break`:

```csharp
using (var reader = new StreamReader("data.txt"))
{
    string text = reader.ReadToEnd();
}  // здесь reader.Dispose()
```

Компилятор разворачивает это ровно в `try/finally` из предыдущей части, только с проверкой на `null`. Переменная из `using` доступна только внутри блока, и присвоить ей другое значение нельзя.

**Объявление `using`** — короткая форма без скобок и блока. `Dispose` вызывается в конце области видимости переменной — обычно в конце метода:

```csharp
void Copy(string from, string to)
{
    using var input = File.OpenRead(from);
    using var output = File.Create(to);
    input.CopyTo(output);
}  // здесь output.Dispose(), затем input.Dispose()
```

**Освобождаются в обратном порядке**: последний созданный — первым. Это логично: то, что создано позже, может зависеть от созданного раньше. Например, команда базы данных использует соединение, поэтому сначала освобождают команду, потом соединение.

```csharp
using (var a = new Resource("A"))
using (var b = new Resource("B"))
{
    Console.Write("работа ");
}
// работа, закрыт B, закрыт A
```

Объявление удобнее, но держит ресурс до конца области. Если после работы с файлом метод ещё долго что-то делает, лучше блок `using`: файл закроется сразу.

```quiz
id: using-order
type: output
prompt: Что выведет код?
code: |
  using (var a = new Resource("A"))
  using (var b = new Resource("B"))
  {
      Console.Write("работа ");
  }

  public class Resource : IDisposable
  {
      private readonly string _name;

      public Resource(string name)
      {
          _name = name;
          Console.Write($"открыт {_name} ");
      }

      public void Dispose() => Console.Write($"закрыт {_name} ");
  }
answer: "открыт A открыт B работа закрыт B закрыт A"
explain: |
  Ресурсы открываются по порядку, а закрываются в обратном: последний созданный освобождается первым.
variants:
  - code: |
      Run();
      Console.Write("конец");

      static void Run()
      {
          using var a = new Resource("A");
          using var b = new Resource("B");
          Console.Write("работа ");
      }

      public class Resource : IDisposable
      {
          private readonly string _name;

          public Resource(string name)
          {
              _name = name;
              Console.Write($"открыт {_name} ");
          }

          public void Dispose() => Console.Write($"закрыт {_name} ");
      }
    answer: "открыт A открыт B работа закрыт B закрыт A конец"
    explain: |
      Объявления `using` освобождают ресурсы в конце области видимости — при выходе из `Run`, в обратном порядке. Только после этого выполняется код после вызова.
```

```quiz
id: using-exception
type: output
prompt: Что выведет код?
code: |
  try
  {
      using var r = new Resource();
      Console.Write("работа ");
      throw new InvalidOperationException();
  }
  catch (InvalidOperationException)
  {
      Console.Write("ошибка ");
  }

  public class Resource : IDisposable
  {
      public void Dispose() => Console.Write("закрыт ");
  }
answer: "работа закрыт ошибка"
explain: |
  `using` — это `try/finally`: при исключении `Dispose` вызывается до того, как исключение уйдёт из блока. Поэтому «закрыт» печатается раньше, чем срабатывает внешний `catch`.
variants:
  - code: |
      Console.Write(Find(new[] { 1, 5, 9 }, 5));

      static int Find(int[] items, int target)
      {
          using var r = new Resource();
          for (int i = 0; i < items.Length; i++)
          {
              if (items[i] == target)
                  return i;
          }
          return -1;
      }

      public class Resource : IDisposable
      {
          public void Dispose() => Console.Write("закрыт ");
      }
    answer: "закрыт 1"
    explain: |
      `Dispose` вызывается при любом выходе из области, в том числе по `return` из середины цикла. Результат печатается уже после выхода из метода.
```

```quiz
id: using-declaration
type: choice
prompt: В методе написано using var file = File.OpenRead(path); затем идёт долгий расчёт, который файл уже не использует. Когда файл закроется?
options:
  - "В конце метода, после расчёта"
  - "Сразу после последнего обращения к file"
  - "Когда сборщик мусора соберёт объект"
  - "Сразу после строки с using"
answer: 0
explain: |
  Объявление `using` вызывает `Dispose` в конце области видимости переменной, то есть в конце метода. Чтобы закрыть файл раньше, работу с ним помещают в блок `using (...) { ... }`.
variants:
  - prompt: В каком порядке вызовутся Dispose для объявлений using var connection = ...; using var command = ...; в одном методе?
    options:
      - "Сначала command, потом connection"
      - "Сначала connection, потом command"
      - "Одновременно"
      - "Порядок не определён"
    answer: 0
    explain: |
      Освобождение идёт в обратном порядке создания. Команда зависит от соединения, поэтому её и нужно освободить первой.
```

```quiz
id: using-fix
type: find-bug
prompt: При исключении в Process файл может остаться открытым. В какой строке нужно исправить код?
code: |
  static void Handle(string path)
  {
      var stream = File.OpenRead(path);
      Process(stream);
      stream.Dispose();
  }
answer: [3, 5]
explain: |
  Если `Process` бросит исключение, до `stream.Dispose()` дело не дойдёт. Нужно `using var stream = File.OpenRead(path);` в строке 3 — тогда `Dispose` вызовется при любом выходе, а ручной вызов в строке 5 не нужен.
```

::::

::::part Свой IDisposable

Свой класс должен реализовать `IDisposable`, если он **владеет** чем-то, что нужно освобождать: полем-потоком, соединением, таймером. Тогда его `Dispose` освобождает всё, чем он владеет:

```csharp
public sealed class CsvWriter : IDisposable
{
    private readonly StreamWriter _writer;
    private bool _disposed;

    public CsvWriter(string path) => _writer = new StreamWriter(path);

    public void WriteRow(params string[] cells)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _writer.WriteLine(string.Join(";", cells));
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _writer.Dispose();
        _disposed = true;
    }
}
```

Правила, которые здесь видны:

- **`Dispose` можно вызывать много раз**, повторные вызовы ничего не делают. Объект может освободиться и через `using`, и вручную — второй вызов не должен падать.
- **После `Dispose` объектом пользоваться нельзя.** Методы бросают `ObjectDisposedException` — наследника `InvalidOperationException`: объект в неподходящем состоянии.
- **Освобождают только своё.** Если поток передали в конструктор снаружи, решать, когда его закрыть, должен тот, кто его создал. Поэтому у многих классов есть параметр вроде `leaveOpen`.

**Не только ресурсы.** `using` годится для любого действия «сделать в конце»: вернуть настройку, снять отметку, записать время работы. Метод возвращает объект, который в `Dispose` всё возвращает назад:

```csharp
using (logger.BeginScope("Заказ 42"))
{
    logger.LogInformation("Оплачен");  // в логе будет пометка «Заказ 42»
}                                      // пометка снята
```

**Асинхронное освобождение.** Если для освобождения нужно, например, дописать данные по сети, класс реализует `IAsyncDisposable` с методом `DisposeAsync`, и пишут `await using`. Об `async` и `await` — в разделе об асинхронности.

```quiz
id: dispose-twice
type: output
prompt: Что выведет код?
code: |
  var log = new Log();
  using (log)
  {
      log.Write("A");
  }
  log.Dispose();
  try
  {
      log.Write("B");
  }
  catch (ObjectDisposedException)
  {
      Console.Write("закрыт");
  }

  public sealed class Log : IDisposable
  {
      private bool _disposed;

      public void Write(string text)
      {
          ObjectDisposedException.ThrowIf(_disposed, this);
          Console.Write(text + " ");
      }

      public void Dispose()
      {
          if (_disposed)
              return;

          Console.Write("dispose ");
          _disposed = true;
      }
  }
answer: "A dispose закрыт"
explain: |
  `using` вызвал `Dispose`. Повторный вызов ничего не делает: флаг уже стоит. После освобождения `Write` бросает `ObjectDisposedException`.
variants:
  - code: |
      var log = new Log();
      log.Write("A");
      log.Dispose();
      log.Dispose();
      try
      {
          log.Write("B");
      }
      catch (InvalidOperationException)
      {
          Console.Write("нельзя");
      }

      public sealed class Log : IDisposable
      {
          private bool _disposed;

          public void Write(string text)
          {
              ObjectDisposedException.ThrowIf(_disposed, this);
              Console.Write(text + " ");
          }

          public void Dispose()
          {
              if (_disposed)
                  return;

              Console.Write("dispose ");
              _disposed = true;
          }
      }
    answer: "A dispose нельзя"
    explain: |
      Второй `Dispose` ничего не делает. `ObjectDisposedException` — наследник `InvalidOperationException`, поэтому его ловит `catch (InvalidOperationException)`.
```

```quiz
id: own-dispose
type: choice
prompt: Класс ReportBuilder хранит в поле FileStream, который сам открывает в конструкторе. Что ему нужно?
options:
  - "Реализовать IDisposable и в Dispose освободить поток"
  - "Ничего: поток закроет сборщик мусора"
  - "Закрыть поток в конструкторе сразу после открытия"
  - "Вызывать Dispose потока в каждом методе"
answer: 0
explain: |
  Класс владеет ресурсом, значит, отвечает за его освобождение. Пользователи класса будут вызывать `Dispose` у `ReportBuilder`, а он освободит поток.
variants:
  - prompt: Класс Exporter получает уже открытый Stream в конструкторе и пишет в него. Должен ли Exporter закрывать этот поток в своём Dispose?
    options:
      - "По умолчанию нет: поток создал и закроет вызывающий код"
      - "Да, всегда: кто последний пользовался, тот и закрывает"
      - "Да, иначе поток никогда не закроется"
      - "Нет, потому что Stream нельзя закрыть дважды"
    answer: 0
    explain: |
      Освобождают то, чем владеют. Поток пришёл снаружи, им может пользоваться кто-то ещё. Поэтому у многих классов есть параметр вроде `leaveOpen`, который явно говорит, кто владелец.
```

:::level middle

**Финализатор и полный шаблон Dispose.** Если класс напрямую держит неуправляемый ресурс — например, дескриптор операционной системы в поле `IntPtr`, — нужна страховка на случай, когда `Dispose` забыли вызвать. Это **финализатор** `~ClassName()`: его вызывает сборщик мусора перед тем, как освободить память объекта. Классический шаблон:

```csharp
public class NativeBuffer : IDisposable
{
    private IntPtr _handle;  // неуправляемый ресурс
    private bool _disposed;

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);  // финализатор больше не нужен
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            // освободить управляемые объекты-поля (у них свой Dispose)
        }
        FreeHandle(_handle);  // неуправляемое — в обоих случаях
        _disposed = true;
    }

    ~NativeBuffer() => Dispose(disposing: false);
}
```

`disposing` отличает вызов из `Dispose` (можно трогать другие объекты) от вызова из финализатора (другие объекты уже могли быть собраны, трогать их нельзя). На практике свой финализатор почти никогда не пишут: дескриптор оборачивают в готовый класс-наследник `SafeHandle`, у которого финализатор уже есть, а свой класс делают `sealed` с простым `Dispose`, как `CsvWriter` выше.

```quiz
id: suppress-finalize
type: choice
level: middle
prompt: Зачем в Dispose вызывают GC.SuppressFinalize(this)?
options:
  - "Ресурс уже освобождён, поэтому финализатор вызывать не нужно — объект соберётся быстрее"
  - "Чтобы сборщик мусора никогда не собрал объект"
  - "Чтобы немедленно запустить сборку мусора"
  - "Чтобы финализатор вызвался сразу после Dispose"
answer: 0
explain: |
  Финализатор — страховка на случай, если `Dispose` забыли. Если `Dispose` вызвали, страховка не нужна. Объект с финализатором переживает лишнюю сборку мусора, а `SuppressFinalize` это отменяет.
```

:::

::::

::::practice

```quiz
id: connection-task
type: code
lang: csharp
prompt: |
  Допишите класс `Connection`. Конструктор увеличивает статический счётчик `Open`, `Dispose` уменьшает его — но только при первом вызове. `Send` после `Dispose` бросает `ObjectDisposedException`, а до него добавляет сообщение в список `Sent`.
starter: |
  public sealed class Connection : IDisposable
  {
      public static int Open { get; set; }

      public List<string> Sent { get; } = new();

      public Connection()
      {
      }

      public void Send(string message)
      {
      }

      public void Dispose()
      {
      }
  }
tests: |
  Connection.Open = 0;
  using (var c = new Connection())
  {
      c.Send("a");
      Assert.Equal(1, Connection.Open);
      Assert.Equal(new List<string> { "a" }, c.Sent);
  }
  Assert.Equal(0, Connection.Open);
  var d = new Connection();
  d.Dispose();
  d.Dispose();
  Assert.Equal(0, Connection.Open);
  Assert.Throws<ObjectDisposedException>(() => d.Send("b"));
  Assert.Equal(new List<string>(), d.Sent);
solution: |
  public sealed class Connection : IDisposable
  {
      private bool _disposed;

      public static int Open { get; set; }

      public List<string> Sent { get; } = new();

      public Connection()
      {
          Open++;
      }

      public void Send(string message)
      {
          ObjectDisposedException.ThrowIf(_disposed, this);
          Sent.Add(message);
      }

      public void Dispose()
      {
          if (_disposed)
              return;

          Open--;
          _disposed = true;
      }
  }
explain: |
  Флаг `_disposed` делает повторный `Dispose` безопасным и запрещает работу после освобождения. Без флага второй `Dispose` уменьшил бы счётчик ещё раз.
variants:
  - prompt: |
      Допишите класс `Lease`. Конструктор добавляет имя в статический список `Taken`, `Dispose` убирает его оттуда — но только при первом вызове. `Use` после `Dispose` бросает `ObjectDisposedException`, а до него возвращает строку `"use " + имя`.
    starter: |
      public sealed class Lease : IDisposable
      {
          public static List<string> Taken { get; } = new();

          private readonly string _name;

          public Lease(string name)
          {
              _name = name;
          }

          public string Use()
          {
          }

          public void Dispose()
          {
          }
      }
    tests: |
      Lease.Taken.Clear();
      var a = new Lease("a");
      using (var b = new Lease("b"))
      {
          Assert.Equal("use b", b.Use());
          Assert.Equal(new List<string> { "a", "b" }, Lease.Taken);
      }
      Assert.Equal(new List<string> { "a" }, Lease.Taken);
      a.Dispose();
      a.Dispose();
      Assert.Equal(new List<string>(), Lease.Taken);
      Assert.Throws<ObjectDisposedException>(() => a.Use());
    solution: |
      public sealed class Lease : IDisposable
      {
          public static List<string> Taken { get; } = new();

          private readonly string _name;
          private bool _disposed;

          public Lease(string name)
          {
              _name = name;
              Taken.Add(name);
          }

          public string Use()
          {
              ObjectDisposedException.ThrowIf(_disposed, this);
              return "use " + _name;
          }

          public void Dispose()
          {
              if (_disposed)
                  return;

              Taken.Remove(_name);
              _disposed = true;
          }
      }
    explain: |
      Флаг `_disposed` делает повторный `Dispose` безопасным и запрещает работу после освобождения.
```

```quiz
id: indent-task
type: code
lang: csharp
prompt: |
  Допишите метод `Indent`: он увеличивает `Level` на 1 и возвращает объект `IDisposable`, чей `Dispose` уменьшает `Level` обратно на 1. Так отступ можно включать блоком `using (writer.Indent()) { ... }`. Используйте готовый класс `Restore`.
starter: |
  public class TreeWriter
  {
      public int Level { get; private set; }

      public IDisposable Indent()
      {
      }

      private sealed class Restore(Action action) : IDisposable
      {
          public void Dispose() => action();
      }
  }
tests: |
  var w = new TreeWriter();
  using (w.Indent())
  {
      Assert.Equal(1, w.Level);
      using (w.Indent())
          Assert.Equal(2, w.Level);
      Assert.Equal(1, w.Level);
  }
  Assert.Equal(0, w.Level);
  try
  {
      using (w.Indent())
          throw new InvalidOperationException();
  }
  catch (InvalidOperationException)
  {
  }
  Assert.Equal(0, w.Level);
solution: |
  public class TreeWriter
  {
      public int Level { get; private set; }

      public IDisposable Indent()
      {
          Level++;
          return new Restore(() => Level--);
      }

      private sealed class Restore(Action action) : IDisposable
      {
          public void Dispose() => action();
      }
  }
explain: |
  `using` вызывает `Dispose` при любом выходе из блока, даже при исключении, поэтому отступ всегда вернётся. Так устроены, например, области логирования `logger.BeginScope(...)`.
variants:
  - prompt: |
      Допишите метод `Mute`: он ставит `Muted = true` и возвращает объект `IDisposable`, чей `Dispose` возвращает `Muted` прежнее значение (оно могло быть и `true`). Используйте готовый класс `Restore`.
    starter: |
      public class Speaker
      {
          public bool Muted { get; private set; }

          public IDisposable Mute()
          {
          }

          private sealed class Restore(Action action) : IDisposable
          {
              public void Dispose() => action();
          }
      }
    tests: |
      var s = new Speaker();
      using (s.Mute())
      {
          Assert.True(s.Muted);
          using (s.Mute())
              Assert.True(s.Muted);
          Assert.True(s.Muted);
      }
      Assert.False(s.Muted);
      try
      {
          using (s.Mute())
              throw new InvalidOperationException();
      }
      catch (InvalidOperationException)
      {
      }
      Assert.False(s.Muted);
    solution: |
      public class Speaker
      {
          public bool Muted { get; private set; }

          public IDisposable Mute()
          {
              bool previous = Muted;
              Muted = true;
              return new Restore(() => Muted = previous);
          }

          private sealed class Restore(Action action) : IDisposable
          {
              public void Dispose() => action();
          }
      }
    explain: |
      Прежнее значение запоминается в локальной переменной, и лямбда его захватывает. Во вложенном `using` прежнее значение уже `true`, поэтому внешний блок остаётся без звука, пока не закончится.
```

::::

::::traps

- **Сборщик мусора не вызывает `Dispose`.** Есть `Dispose` — вызывайте сами, лучше через `using`.
- **Ручной `Dispose` после работы не сработает при исключении.** `using` — это `try/finally`.
- **Освобождение идёт в обратном порядке** создания.
- **Объявление `using var` держит ресурс до конца области.** Нужно закрыть раньше — блок `using`.
- **`Dispose` должен выдерживать повторный вызов**, а методы после него — бросать `ObjectDisposedException`.
- **Освобождайте только то, чем владеете.** Объект, полученный снаружи, закрывает его создатель.

::::

::::summary

```quiz
id: disposable-recall
type: recall
prompt: Зачем нужен IDisposable, как работает using и как правильно реализовать свой Dispose?
answer: |
  **Зачем:** сборщик мусора освобождает только память и не знает, когда закрыть файл, соединение, сокет. `IDisposable.Dispose()` освобождает такой ресурс сразу; вызывает его тот, кто создал объект.
  **using:** `using (var x = ...) { }` и объявление `using var x = ...;` разворачиваются в `try/finally`, поэтому `Dispose` вызывается при любом выходе — обычном, `return`, исключении. Блок освобождает в конце блока, объявление — в конце области видимости. Несколько ресурсов освобождаются в обратном порядке.
  **Свой Dispose:** нужен, если класс владеет освобождаемым (поле-поток, соединение). `Dispose` освобождает своё, повторный вызов ничего не делает (флаг `_disposed`), методы после освобождения бросают `ObjectDisposedException`. Не закрывать то, что пришло снаружи (`leaveOpen`). Асинхронно — `IAsyncDisposable` и `await using`.
  **Middle:** финализатор `~T()` — страховка для неуправляемого ресурса, шаблон `Dispose(bool disposing)` и `GC.SuppressFinalize(this)`; на практике — `SafeHandle` и `sealed`-класс с простым `Dispose`.
```

::::

::::test

```quiz
id: test-unmanaged
type: multi
part: "Ресурсы и интерфейс IDisposable"
prompt: Какие из объектов держат ресурс, который нужно освободить через Dispose?
options:
  - "FileStream"
  - "Соединение с базой данных"
  - "List<int>"
  - "string"
answer: [0, 1]
explain: |
  Поток держит дескриптор файла, соединение — место в пуле и сессию на сервере. Список и строка — просто память, её освободит сборщик мусора, `IDisposable` у них нет.
```

```quiz
id: test-dispose-meaning
type: choice
part: "Ресурсы и интерфейс IDisposable"
prompt: Что означает вызов Dispose() у объекта?
options:
  - "Освободить ресурсы объекта прямо сейчас"
  - "Немедленно удалить объект из памяти"
  - "Запустить сборку мусора"
  - "Сбросить объект в начальное состояние, чтобы использовать снова"
answer: 0
explain: |
  `Dispose` закрывает файл, возвращает соединение и т. п. Память самого объекта освободит сборщик мусора позже, когда на объект не останется ссылок. Пользоваться объектом после `Dispose` нельзя.
```

```quiz
id: test-manual-dispose
type: choice
part: "Ресурсы и интерфейс IDisposable"
prompt: Чем опасен код var r = new StreamReader(path); var text = r.ReadToEnd(); r.Dispose();?
options:
  - "Если ReadToEnd бросит исключение, Dispose не вызовется и файл останется открытым"
  - "Dispose нельзя вызывать вручную"
  - "Файл закроется до чтения"
  - "Ничем, это правильный и надёжный код"
answer: 0
explain: |
  Ручной вызов в конце не выполнится, если раньше было исключение. Надёжно — `try/finally` или `using`.
```

```quiz
id: test-using-expands
type: choice
part: "Инструкция using"
prompt: Во что компилятор разворачивает блок using?
options:
  - "В try/finally с вызовом Dispose в finally"
  - "В try/catch, который подавляет исключения"
  - "В вызов Dispose в начале блока"
  - "В финализатор объекта"
answer: 0
explain: |
  `using` — короткая запись `try { ... } finally { x?.Dispose(); }`. Исключения он не ловит: после `Dispose` исключение уходит дальше.
```

```quiz
id: test-using-order
type: output
part: "Инструкция using"
prompt: Что выведет код?
code: |
  using var first = new Tag("1");
  using var second = new Tag("2");
  using var third = new Tag("3");
  Console.Write("| ");

  public class Tag(string name) : IDisposable
  {
      public void Dispose() => Console.Write(name);
  }
answer: "| 321"
explain: |
  Объявления `using` освобождаются в конце области — здесь в конце программы — в порядке, обратном созданию.
variants:
  - code: |
      using (var first = new Tag("1"))
      {
          using var second = new Tag("2");
          Console.Write("| ");
      }
      using var third = new Tag("3");
      Console.Write(" |");

      public class Tag(string name) : IDisposable
      {
          public void Dispose() => Console.Write(name);
      }
    answer: "| 21 |3"
    explain: |
      `second` объявлен внутри блока, его область кончается вместе с блоком: сначала освобождается `second`, потом `first`. `third` освобождается в конце программы, после последней печати.
```

```quiz
id: test-using-return
type: output
part: "Инструкция using"
prompt: Что выведет код?
code: |
  Console.Write(Read());

  static string Read()
  {
      using (var t = new Tag())
      {
          return "данные ";
      }
  }

  public class Tag : IDisposable
  {
      public void Dispose() => Console.Write("закрыт ");
  }
answer: "закрыт данные"
explain: |
  `return` внутри `using` не мешает `Dispose`: он выполняется перед выходом из метода, а печать результата идёт уже после.
```

```quiz
id: test-using-scope
type: choice
part: "Инструкция using"
prompt: Чем using var x = ...; отличается от using (var x = ...) { ... }?
options:
  - "Объявление освобождает объект в конце области видимости переменной, блок — в конце блока"
  - "Объявление не вызывает Dispose при исключении"
  - "Блок освобождает объект сразу после создания"
  - "Ничем, кроме того что объявление работает только с файлами"
answer: 0
explain: |
  Обе формы разворачиваются в `try/finally`. Разница только в том, где кончается область: у объявления — в конце окружающего блока или метода.
```

```quiz
id: test-own-disposable
type: choice
part: "Свой IDisposable"
prompt: Когда своему классу нужно реализовать IDisposable?
options:
  - "Когда он владеет объектом, который нужно освобождать: потоком, соединением, таймером"
  - "Всегда, чтобы сборщик мусора быстрее его собрал"
  - "Когда в нём больше десяти полей"
  - "Когда объект хранится в списке"
answer: 0
explain: |
  `IDisposable` говорит пользователям класса: «у меня есть ресурс, освободи меня». Если освобождать нечего, интерфейс не нужен.
```

```quiz
id: test-dispose-idempotent
type: find-bug
part: "Свой IDisposable"
prompt: Второй вызов Dispose ломает счётчик открытых соединений. В какой строке не хватает проверки?
code: |
  public sealed class Session : IDisposable
  {
      public static int Active;
      private bool _disposed;

      public Session() => Active++;

      public void Dispose()
      {
          Active--;
          _disposed = true;
      }
  }
answer: 10
explain: |
  Перед `Active--` нужна проверка `if (_disposed) return;` — иначе каждый повторный `Dispose` снова уменьшает счётчик. `Dispose` должен выдерживать многократный вызов.
```

```quiz
id: test-after-dispose
type: choice
part: "Свой IDisposable"
prompt: Что принято делать в методах объекта, если их вызвали после Dispose?
options:
  - "Бросать ObjectDisposedException"
  - "Молча ничего не делать"
  - "Заново открыть ресурс и продолжить"
  - "Вызвать Dispose ещё раз"
answer: 0
explain: |
  Освобождённым объектом пользоваться нельзя, и это ошибка вызывающего кода. Её сообщают исключением `ObjectDisposedException`, проще всего через `ObjectDisposedException.ThrowIf(_disposed, this)`.
```

```quiz
id: test-scope-pattern
type: output
part: "Свой IDisposable"
prompt: Что выведет код?
code: |
  var log = new Log();
  using (log.Scope("A"))
  {
      log.Write("1");
      using (log.Scope("B"))
          log.Write("2");
      log.Write("3");
  }

  public class Log
  {
      private readonly List<string> _scopes = new();

      public void Write(string text) => Console.Write($"{string.Join("/", _scopes)}:{text} ");

      public IDisposable Scope(string name)
      {
          _scopes.Add(name);
          return new Restore(() => _scopes.RemoveAt(_scopes.Count - 1));
      }

      private sealed class Restore(Action action) : IDisposable
      {
          public void Dispose() => action();
      }
  }
answer: "A:1 A/B:2 A:3"
explain: |
  `Scope` добавляет имя, а `Dispose` возвращённого объекта убирает последнее. Внутренний `using` снимает `B`, и третья запись снова только с `A`.
```

```quiz
id: test-leave-open
type: choice
part: "Свой IDisposable"
level: middle
prompt: |
  Зачем у `new StreamReader(stream, leaveOpen: true)` параметр `leaveOpen`?
options:
  - "Чтобы Dispose читателя не закрывал поток, которым владеет вызывающий код"
  - "Чтобы читатель не закрывал файл даже после завершения программы"
  - "Чтобы чтение шло быстрее за счёт буфера"
  - "Чтобы поток открылся заново после Dispose"
answer: 0
explain: |
  По умолчанию читатель считает поток своим и закрывает его в `Dispose`. Если поток создал и ещё использует вызывающий код, `leaveOpen: true` оставляет решение ему.
```

```quiz
id: test-finalizer
type: choice
part: "Свой IDisposable"
level: middle
prompt: Для чего нужен финализатор ~ClassName()?
options:
  - "Страховка: освободить неуправляемый ресурс, если Dispose забыли вызвать"
  - "Замена Dispose, которую вызывает using"
  - "Чтобы объект освобождался сразу при выходе из метода"
  - "Чтобы запретить сборщику мусора собирать объект"
answer: 0
explain: |
  Финализатор вызывает сборщик мусора — когда-нибудь, перед освобождением памяти. Это запасной путь. Основной — `Dispose`, после которого `GC.SuppressFinalize(this)` отменяет финализатор.
```

::::
