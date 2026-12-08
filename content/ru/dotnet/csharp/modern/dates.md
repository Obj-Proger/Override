---
id: csharp.modern.dates
title: Дата и время
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 4
requires: [csharp.modern.formatting, csharp.oop.struct]
quickCheck: [timespan-total, utc-store, add-months, dateonly-pick]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-dates
type: output
prompt: Что выведет код?
code: |
  var start = new DateTime(2025, 1, 30);
  var end = start.AddDays(3);
  Console.WriteLine(end.ToString("yyyy-MM-dd"));
answer: "2025-02-02"
explain: |
  `AddDays` сам переходит через границу месяца: 30 января + 3 дня = 2 февраля.
variants:
  - code: |
      var start = new DateTime(2024, 2, 28);
      var end = start.AddDays(1);
      Console.WriteLine(end.ToString("yyyy-MM-dd"));
    answer: "2024-02-29"
    explain: |
      2024 — високосный год, в феврале 29 дней. `AddDays` это учитывает.
```

::::

::::part DateTime и TimeSpan

### Почему даты — это сложно

Кажется, что дата — это просто «год, месяц, день, часы». Но на деле:

- в месяцах разное число дней, есть високосные годы;
- в разных городах в один момент разное время;
- в некоторых странах часы переводят летом и зимой.

Поэтому дату нельзя хранить строкой или считать вручную. В .NET для этого есть готовые типы, и главное — понимать, какой для чего.

### DateTime — дата и время

`DateTime` — структура, которая хранит дату и время с точностью до 100 наносекунд.

```csharp
var birthday = new DateTime(1990, 5, 17);           // 17 мая 1990, 00:00
var meeting = new DateTime(2025, 3, 7, 14, 30, 0);  // 7 марта 2025, 14:30

Console.WriteLine(meeting.Year);       // 2025
Console.WriteLine(meeting.DayOfWeek);  // Friday
```

`DateTime` — **неизменяемый** тип. Методы `AddDays`, `AddHours`, `AddMonths` не меняют дату, а **возвращают новую**:

```csharp
var d = new DateTime(2025, 1, 1);
d.AddDays(10);      // результат потерян
d = d.AddDays(10);  // правильно: 11 января
```

### TimeSpan — промежуток времени

`TimeSpan` — это **длительность**: «2 часа 15 минут», «3 дня». Не момент, а отрезок.

Разность двух дат даёт `TimeSpan`:

```csharp
var start = new DateTime(2025, 3, 7, 9, 0, 0);
var end = new DateTime(2025, 3, 7, 17, 30, 0);
TimeSpan work = end - start;

Console.WriteLine(work);               // 08:30:00
Console.WriteLine(work.Hours);         // 8 — только часы
Console.WriteLine(work.Minutes);       // 30 — только минуты
Console.WriteLine(work.TotalMinutes);  // 510 — вся длительность в минутах
```

Самая частая ошибка: путать `Minutes` и `TotalMinutes`.

- `Minutes` — **часть** длительности: минуты без часов (от 0 до 59).
- `TotalMinutes` — **вся** длительность, переведённая в минуты (`double`).

Аналогия: на часах 8:30. «Минутная стрелка» показывает 30 — это `Minutes`. А всего прошло 510 минут — это `TotalMinutes`.

Создают `TimeSpan` удобными методами: `TimeSpan.FromMinutes(90)`, `TimeSpan.FromHours(2)`, `TimeSpan.FromSeconds(30)`.

### Месяцы — особый случай

`AddMonths` учитывает длину месяца: если такого дня нет, берётся последний день месяца.

```csharp
var d = new DateTime(2025, 1, 31);
Console.WriteLine(d.AddMonths(1).ToString("yyyy-MM-dd"));  // 2025-02-28
```

Поэтому «месяц» нельзя заменить на `AddDays(30)`: это разные вещи.

```quiz
id: timespan-total
type: output
prompt: Что выведет код?
code: |
  var t = TimeSpan.FromMinutes(135);
  Console.WriteLine($"{t.Hours} {t.Minutes} {t.TotalMinutes}");
answer: "2 15 135"
explain: |
  135 минут — это 2 часа 15 минут. `Hours` и `Minutes` — части длительности, а `TotalMinutes` — вся длительность в минутах.
variants:
  - code: |
      var t = TimeSpan.FromHours(26);
      Console.WriteLine($"{t.Days} {t.Hours} {t.TotalHours}");
    answer: "1 2 26"
    explain: |
      26 часов — это 1 день и 2 часа. `Hours` показывает только часы сверх целых дней, а `TotalHours` — всю длительность.
```

```quiz
id: add-months
type: output
prompt: Что выведет код?
code: |
  var d = new DateTime(2025, 3, 31);
  Console.WriteLine(d.AddMonths(1).ToString("yyyy-MM-dd"));
answer: "2025-04-30"
explain: |
  В апреле 30 дней. `AddMonths` не может поставить 31 апреля и берёт последний день месяца.
variants:
  - code: |
      var d = new DateTime(2024, 1, 31);
      Console.WriteLine(d.AddMonths(1).ToString("yyyy-MM-dd"));
    answer: "2024-02-29"
    explain: |
      2024 год високосный, в феврале 29 дней. Это и есть последний день месяца.
```

```quiz
id: immutable-date
type: find-bug
prompt: Метод должен вернуть дату через неделю, но возвращает исходную. В какой строке ошибка?
code: |
  static DateTime NextWeek(DateTime date)
  {
      date.AddDays(7);
      return date;
  }
answer: 3
explain: |
  `DateTime` неизменяем: `AddDays` возвращает новую дату, а результат здесь выброшен. Нужно `return date.AddDays(7);` или `date = date.AddDays(7);`.
```

::::

::::part Часовые пояса, UTC и DateTimeOffset

### Одно и то же мгновение

Когда в Москве 15:00, в Лондоне 12:00, а в Новосибирске 19:00. Это **одно мгновение**, просто разные «местные» часы. Чтобы сравнивать моменты из разных мест, нужна общая точка отсчёта — **UTC** (всемирное координированное время). Москва — это UTC+3: к UTC прибавить 3 часа.

### DateTime.Now и DateTime.UtcNow

- `DateTime.Now` — местное время **машины**, где работает код.
- `DateTime.UtcNow` — время по UTC.

На сервере «местное время машины» — случайная настройка: сервер может стоять в другой стране, а в облаке обычно UTC. Поэтому правило:

**Храните и передавайте время в UTC. Переводите в местное только для показа человеку.**

### Свойство Kind

У `DateTime` есть свойство `Kind` — подсказка, что это за время:

- `Utc` — время по UTC (так создаёт `UtcNow`);
- `Local` — местное время машины (так создаёт `Now`);
- `Unspecified` — неизвестно (так создаёт `new DateTime(2025, 3, 7)`).

Проблема в том, что `DateTime` с `Unspecified` — это просто «какие-то часы на циферблате». Непонятно, московские это 15:00 или лондонские. Методы `ToUniversalTime()` и `ToLocalTime()` будут угадывать, и угадают неправильно, если код запустят на другой машине.

### DateTimeOffset — время со смещением

`DateTimeOffset` хранит время **и смещение** от UTC. Значение `2025-03-07 15:00 +03:00` однозначно: это 12:00 по UTC.

```csharp
var moscow = new DateTimeOffset(2025, 3, 7, 15, 0, 0, TimeSpan.FromHours(3));
var london = new DateTimeOffset(2025, 3, 7, 12, 0, 0, TimeSpan.Zero);

Console.WriteLine(moscow == london);    // True: это одно мгновение
Console.WriteLine(moscow.UtcDateTime);  // 07.03.2025 12:00:00 (формат зависит от культуры)
```

Сравнение `DateTimeOffset` идёт по мгновению, а не по цифрам на циферблате. Поэтому для моментов событий (когда создан заказ, когда пришёл платёж) берут `DateTimeOffset` или `DateTime` в UTC. В PostgreSQL этому соответствует тип `timestamptz`.

### Перевод в пояс пользователя

Смещение пояса не постоянно: в странах с переходом на летнее время оно меняется дважды в год. Поэтому для перевода используют не «+3 часа», а **часовой пояс** — `TimeZoneInfo`:

```csharp
var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");
DateTimeOffset local = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone);
```

Пояс знает всю историю правил перевода часов и сам выберет верное смещение для нужной даты.

```quiz
id: utc-store
type: choice
prompt: Сервис сохраняет время создания заказа в базу. Какое значение лучше записать?
options:
  - "DateTime.UtcNow или DateTimeOffset.UtcNow"
  - "DateTime.Now"
  - "Строку DateTime.Now.ToString()"
  - "new DateTime(год, месяц, день) без времени"
answer: 0
explain: |
  Время по UTC одинаково на любом сервере и легко переводится в пояс пользователя при показе. `Now` зависит от настроек машины, а строка ещё и от культуры.
variants:
  - prompt: Почему на сервере опасно использовать DateTime.Now?
    options:
      - "Он возвращает местное время машины, а пояс сервера — случайная настройка"
      - "Он работает медленнее, чем UtcNow, в сто раз"
      - "Он всегда возвращает время по UTC"
      - "Он не учитывает секунды"
    answer: 0
    explain: |
      Один и тот же код на серверах в разных поясах запишет разные значения для одного мгновения. UTC от машины не зависит.
```

```quiz
id: offset-equal
type: output
prompt: Что выведет код?
code: |
  var a = new DateTimeOffset(2025, 6, 1, 10, 0, 0, TimeSpan.FromHours(3));
  var b = new DateTimeOffset(2025, 6, 1, 7, 0, 0, TimeSpan.Zero);
  Console.WriteLine($"{a == b} {a.Hour == b.Hour}");
answer: "True False"
explain: |
  10:00 при смещении +3 и 07:00 по UTC — одно мгновение, поэтому `==` даёт `True`. Но часы на циферблате разные: 10 и 7.
variants:
  - code: |
      var a = new DateTimeOffset(2025, 6, 1, 10, 0, 0, TimeSpan.FromHours(3));
      var b = new DateTimeOffset(2025, 6, 1, 10, 0, 0, TimeSpan.Zero);
      Console.WriteLine($"{a == b} {a < b}");
    answer: "False True"
    explain: |
      10:00 при смещении +3 — это 07:00 UTC, то есть раньше, чем 10:00 UTC. Мгновения разные, и первое меньше.
```

```quiz
id: kind-unspecified
type: choice
prompt: "Какой `Kind` будет у `new DateTime(2025, 3, 7, 15, 0, 0)`?"
options:
  - "Unspecified: неизвестно, в каком это поясе"
  - "Local: местное время машины"
  - "Utc"
  - "Moscow"
answer: 0
explain: |
  Конструктор без указания `Kind` создаёт время без пояса. Его перевод в UTC через `ToUniversalTime()` будет угадыванием.
```

::::

::::part DateOnly, TimeOnly и тестирование

### Когда время не нужно

День рождения — это **дата**, без часов и пояса. Если хранить его в `DateTime`, получится «17 мая 1990, 00:00», и при переводе в другой пояс день может съехать на 16 мая. С .NET 6 есть отдельные типы:

- `DateOnly` — только дата: день рождения, дата выхода на работу, праздник;
- `TimeOnly` — только время суток: «магазин открывается в 09:00».

```csharp
var birthday = new DateOnly(1990, 5, 17);
var opening = new TimeOnly(9, 0);

Console.WriteLine(birthday.AddYears(35));  // 17.05.2025 (формат зависит от культуры)
Console.WriteLine(opening.AddHours(10));   // 19:00
```

`TimeOnly` «ходит по кругу»: 22:00 + 3 часа = 01:00.

### Какой тип выбрать

| Что храним | Тип |
|---|---|
| Момент события (заказ создан, платёж пришёл) | `DateTimeOffset` или `DateTime` в UTC |
| Календарная дата без времени | `DateOnly` |
| Время суток без даты | `TimeOnly` |
| Длительность (таймаут, время работы) | `TimeSpan` |

### Время в тестах

Код, который вызывает `DateTime.UtcNow` прямо внутри, трудно проверить. Как написать тест «скидка действует только по пятницам», если сегодня вторник?

Решение — получать время **снаружи**. Самый простой способ — передать текущее время параметром:

```csharp
static bool IsHappyHour(DateTime now) => now.Hour is >= 17 and < 19;

// в программе
IsHappyHour(DateTime.Now);
// в тесте
Assert.True(IsHappyHour(new DateTime(2025, 3, 7, 18, 0, 0)));
```

В больших приложениях время берут из сервиса, который можно подменить в тестах (об этом — в части для middle).

```quiz
id: dateonly-pick
type: choice
prompt: Какой тип лучше всего подходит для даты рождения сотрудника?
options:
  - "DateOnly"
  - "DateTimeOffset"
  - "TimeSpan"
  - "TimeOnly"
answer: 0
explain: |
  День рождения — календарная дата без времени и пояса. `DateOnly` хранит только её, и день не съедет при переводе поясов.
variants:
  - prompt: Какой тип лучше всего подходит для времени открытия кафе каждый день?
    options:
      - "TimeOnly"
      - "DateTime"
      - "DateOnly"
      - "DateTimeOffset"
    answer: 0
    explain: |
      Время открытия — время суток без конкретной даты. Это ровно то, что хранит `TimeOnly`.
```

```quiz
id: timeonly-wrap
type: output
prompt: Что выведет код?
code: |
  var t = new TimeOnly(22, 30);
  Console.WriteLine(t.AddHours(3).ToString("HH:mm"));
answer: "01:30"
explain: |
  `TimeOnly` хранит только время суток и переходит через полночь по кругу. Дата не меняется, потому что её нет.
```

:::level middle

### TimeProvider

С .NET 8 в библиотеке есть абстрактный класс **`TimeProvider`**. Сервис получает его через конструктор и спрашивает время у него:

```csharp
public class Subscription(TimeProvider clock)
{
    public DateTimeOffset ExpiresAt { get; set; }
    public bool IsActive => clock.GetUtcNow() < ExpiresAt;
}
```

В программе передают `TimeProvider.System` — настоящее время. В тестах — `FakeTimeProvider` из пакета `Microsoft.Extensions.TimeProvider.Testing`: время в нём стоит на месте и двигается командой `Advance(TimeSpan)`. Так проверяют истечение подписок, таймауты и кэш без ожидания.

### Длительность и точный замер

Для замера длительности кода не используют разность `DateTime.Now`: системные часы могут перевести (синхронизация, ручная правка), и замер исказится. Для этого есть `Stopwatch` — он использует монотонный таймер, который только идёт вперёд.

```quiz
id: time-provider
type: choice
level: middle
prompt: Зачем сервису получать время через TimeProvider, а не вызывать DateTimeOffset.UtcNow напрямую?
options:
  - "Чтобы в тестах подменить время и проверить поведение в нужный момент"
  - "TimeProvider точнее показывает время"
  - "UtcNow недоступен в веб-приложениях"
  - "TimeProvider сам переводит время в пояс пользователя"
answer: 0
explain: |
  Зависимость от времени, полученная снаружи, подменяется в тестах. `FakeTimeProvider` позволяет «перемотать» время без ожидания.
```

:::

::::

::::practice

```quiz
id: age-task
type: code
lang: csharp
prompt: |
  Допишите метод `Age`, который возвращает полное число лет на дату `today`. День рождения засчитывается в сам день рождения: человеку, родившемуся 17.05.2000, 17.05.2025 исполняется 25. Родившемуся 29 февраля в невисокосный год день рождения засчитывается 1 марта.
starter: |
  public static class People
  {
      public static int Age(DateOnly birthday, DateOnly today)
      {
      }
  }
tests: |
  Assert.Equal(25, People.Age(new DateOnly(2000, 5, 17), new DateOnly(2025, 5, 17)));
  Assert.Equal(24, People.Age(new DateOnly(2000, 5, 17), new DateOnly(2025, 5, 16)));
  Assert.Equal(0, People.Age(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31)));
  Assert.Equal(24, People.Age(new DateOnly(2000, 2, 29), new DateOnly(2025, 2, 28)));
  Assert.Equal(25, People.Age(new DateOnly(2000, 2, 29), new DateOnly(2025, 3, 1)));
  Assert.Equal(24, People.Age(new DateOnly(2000, 2, 29), new DateOnly(2024, 2, 29)));
solution: |
  public static class People
  {
      public static int Age(DateOnly birthday, DateOnly today)
      {
          int age = today.Year - birthday.Year;
          bool notYet = today.Month < birthday.Month
              || (today.Month == birthday.Month && today.Day < birthday.Day);
          return notYet ? age - 1 : age;
      }
  }
explain: |
  Сначала разница лет, потом поправка: если в этом году день рождения ещё не наступил, вычитаем год. Для 29 февраля: 28 февраля — «ещё не наступил», а 1 марта уже месяц больше. Делить разницу дней на 365 нельзя: високосные годы дадут ошибку на границе.
variants:
  - prompt: |
      Допишите метод `FullMonths`, который возвращает число полных месяцев между `from` и `to` (`to` не раньше `from`). Месяц полный, если день в `to` не меньше дня в `from`: с 15.01 по 15.03 — 2 месяца, с 15.01 по 14.03 — 1 месяц.
    starter: |
      public static class Periods
      {
          public static int FullMonths(DateOnly from, DateOnly to)
          {
          }
      }
    tests: |
      Assert.Equal(2, Periods.FullMonths(new DateOnly(2025, 1, 15), new DateOnly(2025, 3, 15)));
      Assert.Equal(1, Periods.FullMonths(new DateOnly(2025, 1, 15), new DateOnly(2025, 3, 14)));
      Assert.Equal(0, Periods.FullMonths(new DateOnly(2025, 1, 15), new DateOnly(2025, 1, 31)));
      Assert.Equal(13, Periods.FullMonths(new DateOnly(2024, 12, 1), new DateOnly(2026, 1, 5)));
    solution: |
      public static class Periods
      {
          public static int FullMonths(DateOnly from, DateOnly to)
          {
              int months = (to.Year - from.Year) * 12 + (to.Month - from.Month);
              return to.Day < from.Day ? months - 1 : months;
          }
      }
    explain: |
      Разница в месяцах считается через годы и месяцы, а поправка на день убирает неполный последний месяц.
```

```quiz
id: overlap-task
type: code
lang: csharp
prompt: |
  Допишите метод `Overlap`: он получает две встречи (начало и длительность) и возвращает, сколько минут они пересекаются. Если не пересекаются — 0. Встречи, которые только касаются краями (одна кончается в 10:00, другая начинается в 10:00), не пересекаются.
starter: |
  public static class Calendar
  {
      public static double Overlap(DateTime startA, TimeSpan lengthA, DateTime startB, TimeSpan lengthB)
      {
      }
  }
tests: |
  var d = new DateTime(2025, 3, 7);
  Assert.Equal(30.0, Calendar.Overlap(d.AddHours(9), TimeSpan.FromHours(1), d.AddHours(9.5), TimeSpan.FromHours(1)));
  Assert.Equal(0.0, Calendar.Overlap(d.AddHours(9), TimeSpan.FromHours(1), d.AddHours(10), TimeSpan.FromHours(1)));
  Assert.Equal(60.0, Calendar.Overlap(d.AddHours(9), TimeSpan.FromHours(3), d.AddHours(10), TimeSpan.FromHours(1)));
  Assert.Equal(0.0, Calendar.Overlap(d.AddHours(15), TimeSpan.FromMinutes(30), d.AddHours(9), TimeSpan.FromHours(1)));
solution: |
  public static class Calendar
  {
      public static double Overlap(DateTime startA, TimeSpan lengthA, DateTime startB, TimeSpan lengthB)
      {
          DateTime endA = startA + lengthA;
          DateTime endB = startB + lengthB;
          DateTime start = startA > startB ? startA : startB;
          DateTime end = endA < endB ? endA : endB;
          return end > start ? (end - start).TotalMinutes : 0;
      }
  }
explain: |
  Пересечение начинается в позднем из двух начал и кончается в раннем из двух концов. Если конец не позже начала, пересечения нет. `DateTime + TimeSpan` даёт `DateTime`, разность двух `DateTime` — `TimeSpan`, а вся длительность в минутах — `TotalMinutes`.
variants:
  - prompt: |
      Допишите метод `Busy`: он получает список интервалов работы (начало, конец) за один день и возвращает общее время работы как `TimeSpan`. Интервалы не пересекаются. Интервалы, где конец не позже начала, пропускайте.
    starter: |
      public static class Timesheet
      {
          public static TimeSpan Busy(List<(DateTime Start, DateTime End)> intervals)
          {
          }
      }
    tests: |
      var d = new DateTime(2025, 3, 7);
      var list = new List<(DateTime, DateTime)>
      {
          (d.AddHours(9), d.AddHours(12)),
          (d.AddHours(13), d.AddHours(17.5)),
          (d.AddHours(18), d.AddHours(18))
      };
      Assert.Equal(TimeSpan.FromHours(7.5), Timesheet.Busy(list));
      Assert.Equal(TimeSpan.Zero, Timesheet.Busy(new List<(DateTime, DateTime)>()));
    solution: |
      public static class Timesheet
      {
          public static TimeSpan Busy(List<(DateTime Start, DateTime End)> intervals)
          {
              var total = TimeSpan.Zero;
              foreach (var (start, end) in intervals)
              {
                  if (end > start)
                      total += end - start;
              }
              return total;
          }
      }
    explain: |
      `TimeSpan` можно складывать. Начинаем с `TimeSpan.Zero` и прибавляем длительность каждого корректного интервала.
```

::::

::::traps

- **`DateTime` неизменяем:** `d.AddDays(1)` без присваивания ничего не меняет.
- **`Minutes` ≠ `TotalMinutes`.** Первое — часть (0–59), второе — вся длительность.
- **`DateTime.Now` на сервере** зависит от настроек машины. Храните UTC, показывайте местное.
- **`AddMonths(1)` ≠ `AddDays(30)`.** 31 января + месяц = 28 (29) февраля.
- **Смещение пояса меняется** из-за летнего времени: переводите через `TimeZoneInfo`, а не «+3 часа».
- **Дату без времени** (день рождения) храните в `DateOnly`, иначе она может съехать на день.
- **Возраст не считают делением дней на 365.**

::::

::::summary

```quiz
id: dates-recall
type: recall
prompt: Какие типы для даты и времени есть в .NET, чем они отличаются и как правильно хранить время?
answer: |
  **DateTime** — дата и время, неизменяемый (`AddDays` возвращает новый), свойство `Kind`: `Utc`, `Local`, `Unspecified`. **TimeSpan** — длительность; разность дат даёт `TimeSpan`; `Minutes` — часть, `TotalMinutes` — вся длительность. `AddMonths` берёт последний день месяца, если нужного нет.
  **UTC:** `Now` — местное время машины, `UtcNow` — UTC. Хранить и передавать в UTC, переводить в местное при показе через `TimeZoneInfo` (смещение меняется из-за летнего времени).
  **DateTimeOffset** — время + смещение, однозначный момент; сравнивается по мгновению. В PostgreSQL — `timestamptz`.
  **DateOnly / TimeOnly** — только дата (день рождения) / только время суток (часы работы).
  **Тесты:** время получать снаружи — параметром или сервисом.
  **Middle:** `TimeProvider` (`GetUtcNow`) и `FakeTimeProvider.Advance` в тестах; замер длительности — `Stopwatch`, а не разность `Now`.
```

::::

::::test

```quiz
id: test-immutable
type: output
part: "DateTime и TimeSpan"
prompt: Что выведет код?
code: |
  var d = new DateTime(2025, 5, 10);
  d.AddDays(5);
  var e = d.AddDays(5);
  Console.WriteLine($"{d.Day} {e.Day}");
answer: "10 15"
explain: |
  Первый вызов `AddDays` создаёт новую дату и выбрасывает её: `d` не меняется. Второй результат сохранён в `e`.
```

```quiz
id: test-total
type: output
part: "DateTime и TimeSpan"
prompt: Что выведет код?
code: |
  var start = new DateTime(2025, 3, 7, 22, 0, 0);
  var end = new DateTime(2025, 3, 8, 1, 30, 0);
  var span = end - start;
  Console.WriteLine($"{span.Hours} {span.TotalHours}");
answer: "3 3.5"
explain: |
  Между 22:00 и 01:30 следующего дня 3 часа 30 минут. `Hours` — целые часы (3), `TotalHours` — вся длительность в часах (3.5).
variants:
  - code: |
      var start = new DateTime(2025, 3, 7, 8, 15, 0);
      var end = new DateTime(2025, 3, 7, 10, 0, 0);
      var span = end - start;
      Console.WriteLine($"{span.Minutes} {span.TotalMinutes}");
    answer: "45 105"
    explain: |
      Длительность — 1 час 45 минут. `Minutes` показывает только 45, а `TotalMinutes` — все 105 минут.
```

```quiz
id: test-addmonths
type: output
part: "DateTime и TimeSpan"
prompt: Что выведет код?
code: |
  var d = new DateTime(2025, 1, 31);
  Console.WriteLine(d.AddMonths(1).Day + " " + d.AddDays(30).Day);
answer: "28 2"
explain: |
  `AddMonths(1)` для 31 января даёт 28 февраля: в феврале 2025 года 28 дней. `AddDays(30)` отсчитывает ровно 30 дней — получается 2 марта.
```

```quiz
id: test-timespan-create
type: multi
part: "DateTime и TimeSpan"
prompt: Какие выражения дают длительность ровно 1,5 часа?
options:
  - "`TimeSpan.FromMinutes(90)`"
  - "`TimeSpan.FromHours(1.5)`"
  - "`new TimeSpan(1, 30, 0)`"
  - "`TimeSpan.FromHours(1) + TimeSpan.FromMinutes(50)`"
answer: [0, 1, 2]
explain: |
  90 минут, 1.5 часа и конструктор (часы, минуты, секунды) с 1 ч 30 мин — одно и то же. 1 час + 50 минут — это 1 ч 50 мин.
```

```quiz
id: test-utc-why
type: choice
part: "Часовые пояса, UTC и DateTimeOffset"
prompt: Почему время событий хранят в UTC?
options:
  - "UTC не зависит от настроек сервера и не меняется из-за летнего времени"
  - "UTC занимает меньше места в базе"
  - "Местное время нельзя записать в базу данных"
  - "UTC точнее местного времени"
answer: 0
explain: |
  Одно мгновение в UTC записывается одинаково на любом сервере. В местное время его переводят при показе конкретному человеку.
```

```quiz
id: test-offset
type: output
part: "Часовые пояса, UTC и DateTimeOffset"
prompt: Что выведет код?
code: |
  var t = new DateTimeOffset(2025, 3, 7, 18, 0, 0, TimeSpan.FromHours(5));
  Console.WriteLine(t.UtcDateTime.Hour);
answer: "13"
explain: |
  Смещение +5 означает, что местное время на 5 часов больше UTC. 18 − 5 = 13.
variants:
  - code: |
      var t = new DateTimeOffset(2025, 3, 7, 2, 0, 0, TimeSpan.FromHours(3));
      Console.WriteLine(t.UtcDateTime.ToString("dd HH"));
    answer: "06 23"
    explain: |
      2:00 при смещении +3 — это 23:00 по UTC предыдущего дня, 6 марта.
```

```quiz
id: test-kind
type: choice
part: "Часовые пояса, UTC и DateTimeOffset"
prompt: Чем плох DateTime с Kind = Unspecified при переводе в UTC?
options:
  - "Неизвестно, в каком поясе это время, и ToUniversalTime будет угадывать по настройкам машины"
  - "Такой DateTime нельзя сравнивать с другими"
  - "Он всегда равен DateTime.MinValue"
  - "Его нельзя форматировать"
answer: 0
explain: |
  `Unspecified` — «какие-то часы на циферблате». `ToUniversalTime` считает их местным временем машины, и на другом сервере получится другой результат.
```

```quiz
id: test-timezone
type: choice
part: "Часовые пояса, UTC и DateTimeOffset"
prompt: Почему для перевода в пояс пользователя берут TimeZoneInfo, а не прибавляют фиксированное смещение?
options:
  - "Смещение пояса меняется из-за перехода на летнее время, а пояс знает все правила"
  - "Прибавлять часы к DateTime запрещено"
  - "TimeZoneInfo работает быстрее сложения"
  - "Смещение всегда равно нулю"
answer: 0
explain: |
  Например, Берлин зимой — UTC+1, летом — UTC+2. `TimeZoneInfo` выберет верное смещение для конкретной даты.
```

```quiz
id: test-pick-type
type: choice
part: "DateOnly, TimeOnly и тестирование"
prompt: Какой тип выбрать для длительности таймаута запроса?
options:
  - "TimeSpan"
  - "TimeOnly"
  - "DateTime"
  - "DateOnly"
answer: 0
explain: |
  Таймаут — длительность, а не момент и не время суток. Это `TimeSpan`.
variants:
  - prompt: Какой тип выбрать для даты государственного праздника?
    options:
      - "DateOnly"
      - "TimeSpan"
      - "TimeOnly"
      - "DateTimeOffset"
    answer: 0
    explain: |
      Праздник — календарная дата без времени. `DateOnly` хранит ровно её.
```

```quiz
id: test-dateonly
type: output
part: "DateOnly, TimeOnly и тестирование"
prompt: Что выведет код?
code: |
  var d = new DateOnly(2025, 12, 31);
  var t = new TimeOnly(23, 45);
  Console.WriteLine(d.AddDays(1).Year + " " + t.AddMinutes(30).ToString("HH:mm"));
answer: "2026 00:15"
explain: |
  `DateOnly` переходит в следующий год. `TimeOnly` переходит через полночь, но даты у него нет — получается просто 00:15.
```

```quiz
id: test-testable
type: choice
part: "DateOnly, TimeOnly и тестирование"
prompt: "Метод `IsWeekend()` внутри вызывает DateTime.Now. Как сделать его проверяемым тестом?"
options:
  - "Передавать дату параметром: IsWeekend(DateTime date)"
  - "Запускать тесты только по выходным"
  - "Вызывать DateTime.UtcNow вместо Now"
  - "Добавить Thread.Sleep до субботы"
answer: 0
explain: |
  Если время приходит снаружи, тест передаёт любую нужную дату. `UtcNow` по-прежнему берёт текущее время, и тест будет зависеть от дня запуска.
```

```quiz
id: test-timeprovider
type: choice
part: "DateOnly, TimeOnly и тестирование"
level: middle
prompt: Как в тесте проверить, что подписка становится неактивной через 30 дней, не ожидая 30 дней?
options:
  - "Передать сервису FakeTimeProvider и вызвать Advance(TimeSpan.FromDays(30))"
  - "Поменять системное время на компьютере"
  - "Запустить тест и подождать"
  - "Вызвать Thread.Sleep(TimeSpan.FromDays(30))"
answer: 0
explain: |
  Если сервис берёт время у `TimeProvider`, в тесте его заменяют на `FakeTimeProvider`. `Advance` сдвигает время мгновенно.
```

```quiz
id: test-stopwatch
type: choice
part: "DateOnly, TimeOnly и тестирование"
level: middle
prompt: Почему длительность операции замеряют через Stopwatch, а не через разность DateTime.Now?
options:
  - "Системные часы могут перевести во время замера, а Stopwatch идёт только вперёд"
  - "DateTime.Now не умеет вычитать"
  - "Stopwatch показывает время в другом поясе"
  - "DateTime.Now недоступен в консольных приложениях"
answer: 0
explain: |
  Часы системы могут измениться из-за синхронизации или ручной правки. `Stopwatch` использует монотонный таймер, не связанный с календарём.
```

::::
