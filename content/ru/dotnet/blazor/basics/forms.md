---
id: blazor.basics.forms
title: Формы, привязка и загрузка данных в Blazor
level: junior
tracks: [frontend, fullstack]
minutes: 50
order: 2
requires: [blazor.basics.components, aspnet.webapi.binding]
quickCheck: [bind-event, bind-component, valid-submit, server-validation]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-bind
type: choice
prompt: "В поле <input @bind=\"name\" /> пользователь печатает текст. Когда по умолчанию обновится поле name?"
options:
  - "Когда поле потеряет фокус или пользователь нажмёт Enter (событие change)"
  - "После каждого символа"
  - "Только при отправке формы"
  - "Никогда, @bind работает в одну сторону"
answer: 0
explain: |
  По умолчанию `@bind` у текстового поля слушает событие `onchange`. Чтобы обновлять на каждый символ, добавляют `@bind:event="oninput"`.
```

::::

::::part Привязка данных

### @bind — две стороны сразу

`@bind` связывает поле ввода с полем компонента в **обе стороны**: значение поля компонента выводится в `input`, а ввод пользователя записывается обратно.

```razor
<input @bind="name" />
<input type="number" @bind="quantity" />
<input type="checkbox" @bind="agree" />
<select @bind="city">
    <option value="msk">Москва</option>
    <option value="spb">Санкт-Петербург</option>
</select>

<p>Привет, @name!</p>

@code {
    private string name = "";
    private int quantity = 1;
    private bool agree;
    private string city = "msk";
}
```

Под капотом это пара: атрибут `value="@name"` и обработчик события, который присваивает новое значение и вызывает перерисовку.

### Когда обновляется значение

- По умолчанию — событие `onchange`: потеря фокуса или Enter.
- `@bind:event="oninput"` — на каждый символ (живой поиск, счётчик символов).
- `@bind:after="Search"` (.NET 7+) — метод, который вызывается **после** записи нового значения. Это правильное место для «сделать что-то при изменении», а не самописный обработчик `@onchange` вместе с `@bind` (так нельзя: `@bind` уже занял это событие).

### Числа и даты

Для `int`, `decimal`, `DateTime` `@bind` сам разбирает текст. Если ввод не разбирается (буквы в числовом поле), значение поля компонента **не меняется**, а `input` возвращается к старому значению. Формат задаётся `@bind:format="yyyy-MM-dd"` для дат. Разбор использует культуру, поэтому `1,5` и `1.5` ведут себя по-разному в зависимости от настроек.

### Привязка к своему компоненту

Чтобы `@bind-Value` работал с вашим компонентом, у него должна быть пара параметров по соглашению: `Value` и `ValueChanged`.

```razor
@* Rating.razor *@
@for (int i = 1; i <= 5; i++)
{
    var star = i;
    <button @onclick="() => Select(star)">@(star <= Value ? "★" : "☆")</button>
}

@code {
    [Parameter] public int Value { get; set; }
    [Parameter] public EventCallback<int> ValueChanged { get; set; }

    private Task Select(int star) => ValueChanged.InvokeAsync(star);
}
```

Родитель пишет `<Rating @bind-Value="review.Stars" />`. Ребёнок не меняет `Value` сам — он сообщает новое значение через `ValueChanged`, родитель записывает его в своё поле и передаёт обратно.

```quiz
id: bind-event
type: choice
prompt: "Счётчик «осталось символов» под полем комментария должен меняться при каждом нажатии клавиши. Что написать?"
options:
  - "<textarea @bind=\"text\" @bind:event=\"oninput\" />"
  - "<textarea @bind=\"text\" />"
  - "<textarea value=\"@text\" />"
  - "<textarea @onchange=\"text\" />"
answer: 0
explain: |
  Без `@bind:event="oninput"` значение обновится только при потере фокуса. Просто `value="@text"` — привязка в одну сторону: ввод не попадёт в поле.
variants:
  - prompt: "Нужно запускать поиск после того, как пользователь выбрал город в <select @bind=\"city\">. Как правильно?"
    options:
      - "@bind:after=\"Search\": метод вызовется после записи нового значения в city"
      - "Добавить @onchange=\"Search\" рядом с @bind"
      - "Вызывать Search в OnAfterRender"
      - "Это невозможно"
    explain: |
      `@bind` уже использует событие `onchange`; второй обработчик того же события не скомпилируется. `@bind:after` создан для этого случая.
```

```quiz
id: bind-component
type: choice
prompt: "Что нужно в компоненте DatePicker, чтобы родитель мог написать <DatePicker @bind-Value=\"order.Date\" />?"
options:
  - "Параметры [Parameter] DateTime Value и [Parameter] EventCallback<DateTime> ValueChanged"
  - "Только параметр Value"
  - "Свойство public DateTime Value без атрибута"
  - "Метод Bind(DateTime)"
answer: 0
explain: |
  `@bind-Value` разворачивается в `Value="..."` и `ValueChanged="..."`. Имена должны совпадать с соглашением `<Имя>` и `<Имя>Changed`.
```

```quiz
id: bind-invalid
type: choice
prompt: "Поле <input type=\"number\" @bind=\"quantity\" /> привязано к int quantity = 3. Пользователь ввёл «abc» и ушёл из поля. Что будет?"
options:
  - "quantity останется 3, а поле вернётся к значению 3"
  - "quantity станет 0"
  - "Приложение упадёт с FormatException"
  - "quantity станет null"
answer: 0
explain: |
  Неразбираемый ввод не меняет значение. Чтобы показать пользователю ошибку, используют `EditForm` с компонентами ввода (`InputNumber`) — они добавляют сообщение в валидацию.
```

::::

::::part EditForm и валидация

### EditForm

`EditForm` — компонент формы, который знает модель и отслеживает её состояние в **`EditContext`**: какие поля менялись и какие у них ошибки.

```razor
<EditForm Model="model" OnValidSubmit="SaveAsync" FormName="signup">
    <DataAnnotationsValidator />
    <ValidationSummary />

    <label>Email <InputText @bind-Value="model.Email" /></label>
    <ValidationMessage For="() => model.Email" />

    <label>Возраст <InputNumber @bind-Value="model.Age" /></label>
    <ValidationMessage For="() => model.Age" />

    <button type="submit">Зарегистрироваться</button>
</EditForm>

@code {
    private SignupModel model = new();

    private async Task SaveAsync() => await Api.SignupAsync(model);
}
```

```csharp
public class SignupModel
{
    [Required(ErrorMessage = "Укажите email")]
    [EmailAddress(ErrorMessage = "Неверный email")]
    public string Email { get; set; } = "";

    [Range(18, 120, ErrorMessage = "Возраст от 18 до 120")]
    public int Age { get; set; }
}
```

### Что за что отвечает

- **`DataAnnotationsValidator`** — подключает проверку атрибутов (`[Required]`, `[Range]`, `[StringLength]`, `[EmailAddress]`, `[Compare]`). Без него атрибуты в форме не работают.
- **`InputText`, `InputNumber`, `InputDate`, `InputSelect`, `InputCheckbox`** — поля, которые сообщают `EditContext` об изменениях и получают CSS-класс `invalid` при ошибке.
- **`ValidationMessage For="..."`** — ошибки одного поля, **`ValidationSummary`** — все ошибки.
- **`OnValidSubmit`** — вызывается, только если проверка прошла; `OnInvalidSubmit` — если нет; `OnSubmit` — всегда, проверку тогда запускают сами (`editContext.Validate()`).

### Проверки, которые не выразить атрибутом

Правило «пароль и подтверждение совпадают» — `[Compare(nameof(Password))]`. Правило из нескольких полей или с обращением к сервису (email уже занят) — через `IValidatableObject`, свой компонент-валидатор с `ValidationMessageStore` или библиотеку FluentValidation. Ошибки с сервера (409, ProblemDetails с ошибками полей) тоже показывают через `ValidationMessageStore`: добавляют сообщение к полю и вызывают `editContext.NotifyValidationStateChanged()`.

### Клиентская проверка — не защита

Валидация в браузере нужна **для удобства** пользователя. Запрос к API можно отправить в обход формы, поэтому сервер проверяет те же правила сам. Удобно, когда модель с атрибутами лежит в общей библиотеке и используется и в Blazor, и в API.

```quiz
id: valid-submit
type: choice
prompt: "Форма с [Required] на полях отправляется даже с пустыми полями. Чего, скорее всего, не хватает внутри EditForm?"
options:
  - "<DataAnnotationsValidator />"
  - "<ValidationSummary />"
  - "Атрибута [Parameter] на модели"
  - "Кнопки type=\"button\""
answer: 0
explain: |
  Без валидатора атрибуты никто не проверяет, и `OnValidSubmit` вызывается всегда. `ValidationSummary` только показывает ошибки.
variants:
  - prompt: "Какой обработчик EditForm вызывается, только если все проверки прошли?"
    options:
      - "OnValidSubmit"
      - "OnSubmit"
      - "OnInvalidSubmit"
      - "OnAfterRender"
    explain: |
      С `OnSubmit` проверку запускают сами через `EditContext.Validate()`.
```

```quiz
id: server-validation
type: choice
prompt: "Валидация в Blazor WebAssembly проверяет, что сумма перевода положительная. Нужна ли такая же проверка в API?"
options:
  - "Да: запрос к API можно отправить в обход формы, клиентская проверка — только для удобства"
  - "Нет, Blazor уже проверил"
  - "Нет, если модель общая"
  - "Только в режиме Server"
answer: 0
explain: |
  Общая модель с атрибутами позволяет не дублировать правила, но проверять их должны обе стороны.
```

```quiz
id: compare-attr
type: choice
prompt: "Как проверить, что поле «Подтверждение пароля» совпадает с полем «Пароль»?"
options:
  - "[Compare(nameof(Password))] на свойстве подтверждения"
  - "[Required] на обоих полях"
  - "[Range] на пароле"
  - "Это нельзя проверить атрибутом"
answer: 0
explain: |
  Для правил сложнее — `IValidatableObject` или FluentValidation.
```

::::

::::part Загрузка данных и отправка

### HttpClient в компонентах

В WebAssembly данные приходят только через HTTP: компонент получает `HttpClient` через `@inject` и вызывает API. Удобные методы — `GetFromJsonAsync<T>`, `PostAsJsonAsync`, `ReadFromJsonAsync<T>`.

```razor
@inject HttpClient Http

@code {
    private OrderDto? order;
    private string? error;

    protected override async Task OnParametersSetAsync()
    {
        try
        {
            order = await Http.GetFromJsonAsync<OrderDto>($"api/orders/{Id}");
        }
        catch (HttpRequestException)
        {
            error = "Не удалось загрузить заказ";
        }
    }

    [Parameter] public int Id { get; set; }
}
```

У компонента три состояния: **загрузка**, **данные**, **ошибка** — разметка должна показывать все три. Загрузка по параметру — в `OnParametersSetAsync`, чтобы при переходе на другой `Id` данные обновились.

В режиме Server компонент уже на сервере и может вызывать сервисы напрямую. Но если компонент может работать в обоих режимах (Auto), обращение к данным прячут за интерфейсом: на сервере — реализация через базу, в браузере — через `HttpClient`.

### Живой поиск: отмена и задержка

Поиск по вводу без защиты отправляет запрос на каждый символ, а ответы приходят в произвольном порядке — на экране может остаться результат старого запроса. Нужны две вещи:

- **задержка (debounce)** — ждать паузу во вводе, например 300 мс, и только потом искать;
- **отмена** — при новом вводе отменять предыдущий запрос через `CancellationTokenSource`, и показывать результат только последнего.

### Двойная отправка

Пользователь дважды нажимает «Оплатить» — уходит два запроса. Защита в интерфейсе: флаг «отправляется», кнопка `disabled` на время запроса, сброс флага в `finally`. Защита на сервере — ключ идемпотентности: интерфейс не единственный клиент.

:::level middle

### Формы в статическом SSR

В .NET 8+ форма может работать без интерактивности: страница рендерится статически, `EditForm` отправляется обычным POST, а данные привязываются к свойству с `[SupplyParameterFromForm]`. Для этого форме нужно уникальное имя (`FormName`), а защиту от CSRF добавляет `AntiforgeryToken` (в `EditForm` — автоматически, нужен `app.UseAntiforgery()`). Это быстро и не держит circuit, но нет мгновенной валидации и живого поиска — их добавляют интерактивные компоненты или улучшенная отправка (`Enhance`).

```quiz
id: ssr-form
type: choice
prompt: "Статическая (не интерактивная) страница Blazor с EditForm. Как значения формы попадают в модель после отправки?"
options:
  - "Через обычный POST и свойство с [SupplyParameterFromForm]; форме нужно имя FormName"
  - "Через SignalR"
  - "Через localStorage"
  - "Формы на статических страницах не работают"
answer: 0
explain: |
  Защиту от CSRF даёт antiforgery-токен, который `EditForm` добавляет сам при включённом `UseAntiforgery`.
```

:::

```quiz
id: three-states
type: choice
prompt: "Какие состояния должен показывать компонент, загружающий данные с API?"
options:
  - "Загрузка, данные и ошибка"
  - "Только данные"
  - "Данные и пустой экран"
  - "Только ошибку"
answer: 0
explain: |
  Без состояния загрузки первый рендер упадёт на `null`, без состояния ошибки сбой сети покажет пустой экран или упадёт.
```

```quiz
id: search-race
type: choice
prompt: "Живой поиск: пользователь набрал «ноут», потом «ноутбук». Ответ на «ноут» пришёл позже и показался на экране. Как это исправить?"
options:
  - "Отменять предыдущий запрос через CancellationTokenSource и показывать только результат последнего запроса"
  - "Увеличить таймаут HttpClient"
  - "Делать запросы синхронно"
  - "Вызвать StateHasChanged дважды"
answer: 0
explain: |
  Ответы приходят в произвольном порядке. Плюс задержка перед поиском убирает лишние запросы на каждый символ.
```

```quiz
id: double-submit
type: find-bug
prompt: "Кнопка должна блокироваться на время оплаты, но после неудачной оплаты остаётся заблокированной навсегда. В какой строке ошибка?"
code: |
  private bool paying;

  private async Task PayAsync()
  {
      paying = true;
      await Api.PayAsync(order);
      paying = false;
  }
answer: [6, 7]
explain: |
  Если `PayAsync` бросит исключение, строка 7 не выполнится. Сброс флага должен быть в `finally`: `try { await Api.PayAsync(order); } finally { paying = false; }`.
```

::::

::::practice

```quiz
id: validate-task
type: code
lang: csharp
prompt: |
  Смоделируйте то, что делает валидатор формы: собирает ошибки по полям. Допишите метод `Validate`: он возвращает словарь «имя поля → список сообщений» только для полей с ошибками. Правила: `Email` — не пустой (`"Укажите email"`) и содержит `@` не первым и не последним символом (`"Неверный email"`; для пустого — только первое сообщение); `Password` — не короче 8 символов (`"Минимум 8 символов"`) и содержит цифру (`"Нужна цифра"`) — оба сообщения, если нарушены оба; `Confirm` совпадает с `Password` (`"Пароли не совпадают"`); `Age` от 18 до 120 (`"Возраст от 18 до 120"`). Порядок полей в словаре не важен, порядок сообщений поля — как в правилах.
starter: |
  public record Signup(string Email, string Password, string Confirm, int Age);

  public static class SignupValidator
  {
      public static Dictionary<string, List<string>> Validate(Signup model)
      {
      }
  }
tests: |
  var ok = SignupValidator.Validate(new Signup("ann@mail.ru", "secret123", "secret123", 30));
  Assert.Equal(0, ok.Count);
  var bad = SignupValidator.Validate(new Signup("", "short", "other", 15));
  Assert.Equal(new List<string> { "Укажите email" }, bad["Email"]);
  Assert.Equal(new List<string> { "Минимум 8 символов", "Нужна цифра" }, bad["Password"]);
  Assert.Equal(new List<string> { "Пароли не совпадают" }, bad["Confirm"]);
  Assert.Equal(new List<string> { "Возраст от 18 до 120" }, bad["Age"]);
  Assert.Equal(4, bad.Count);
  var email = SignupValidator.Validate(new Signup("ann@", "password1", "password1", 18));
  Assert.Equal(new List<string> { "Неверный email" }, email["Email"]);
  Assert.Equal(1, email.Count);
  Assert.Equal(new List<string> { "Неверный email" }, SignupValidator.Validate(new Signup("@x", "password1", "password1", 120))["Email"]);
  Assert.Equal(new List<string> { "Нужна цифра" }, SignupValidator.Validate(new Signup("a@b", "longpassword", "longpassword", 40))["Password"]);
solution: |
  public record Signup(string Email, string Password, string Confirm, int Age);

  public static class SignupValidator
  {
      public static Dictionary<string, List<string>> Validate(Signup model)
      {
          var errors = new Dictionary<string, List<string>>();

          void Add(string field, string message)
          {
              if (!errors.TryGetValue(field, out var list))
                  errors[field] = list = new List<string>();
              list.Add(message);
          }

          if (string.IsNullOrWhiteSpace(model.Email))
              Add(nameof(Signup.Email), "Укажите email");
          else
          {
              int at = model.Email.IndexOf('@');
              if (at <= 0 || at == model.Email.Length - 1)
                  Add(nameof(Signup.Email), "Неверный email");
          }

          if (model.Password.Length < 8)
              Add(nameof(Signup.Password), "Минимум 8 символов");
          if (!model.Password.Any(char.IsDigit))
              Add(nameof(Signup.Password), "Нужна цифра");

          if (model.Confirm != model.Password)
              Add(nameof(Signup.Confirm), "Пароли не совпадают");

          if (model.Age < 18 || model.Age > 120)
              Add(nameof(Signup.Age), "Возраст от 18 до 120");

          return errors;
      }
  }
explain: |
  Так устроен `EditContext`: у каждого поля свой список сообщений, а `ValidationMessage For` показывает список одного поля. Локальная функция `Add` создаёт список при первой ошибке поля. `nameof` защищает имена полей от опечаток и переименований. Пустой email проверяется отдельно, чтобы не показывать две ошибки об одном и том же.
variants:
  - prompt: |
      Смоделируйте разбор числового поля, как это делает привязка: допишите метод `Parse`. Он получает введённый текст и текущее значение и возвращает новое значение и ошибку (`null`, если ошибки нет). Пробелы по краям игнорируются; пустой текст — текущее значение и `"Обязательное поле"`; число разбирается с точкой или запятой как разделителем дробной части (`"1,5"` и `"1.5"` → `1.5`) независимо от культуры; не число — текущее значение и `"Введите число"`; меньше `min` — текущее значение и `"Не меньше <min>"`.
    starter: |
      public static class NumberField
      {
          public static (decimal Value, string? Error) Parse(string text, decimal current, decimal min)
          {
          }
      }
    tests: |
      Assert.Equal((1.5m, (string?)null), NumberField.Parse("1,5", 3m, 0m));
      Assert.Equal((1.5m, (string?)null), NumberField.Parse(" 1.5 ", 3m, 0m));
      Assert.Equal((3m, "Обязательное поле"), NumberField.Parse("  ", 3m, 0m));
      Assert.Equal((3m, "Введите число"), NumberField.Parse("abc", 3m, 0m));
      Assert.Equal((3m, "Введите число"), NumberField.Parse("1.2.3", 3m, 0m));
      Assert.Equal((3m, "Не меньше 1"), NumberField.Parse("0", 3m, 1m));
      Assert.Equal((10m, (string?)null), NumberField.Parse("10", 3m, 1m));
    solution: |
      public static class NumberField
      {
          public static (decimal Value, string? Error) Parse(string text, decimal current, decimal min)
          {
              var trimmed = text.Trim();
              if (trimmed.Length == 0)
                  return (current, "Обязательное поле");

              var normalized = trimmed.Replace(',', '.');
              if (!decimal.TryParse(normalized, System.Globalization.NumberStyles.Number & ~System.Globalization.NumberStyles.AllowThousands,
                      System.Globalization.CultureInfo.InvariantCulture, out var value))
                  return (current, "Введите число");

              if (value < min)
                  return (current, $"Не меньше {min.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

              return (value, null);
          }
      }
    explain: |
      При ошибке возвращается старое значение — так ведёт себя `@bind`: неверный ввод не портит модель. Запятая заменяется точкой, и число разбирается в инвариантной культуре, поэтому результат не зависит от настроек компьютера. Разделители тысяч отключены, иначе `"1,5"` в некоторых сочетаниях разобралось бы не так, как ждёт пользователь.
```

```quiz
id: search-task
type: code
lang: csharp
prompt: |
  Допишите класс `SearchBox` для живого поиска. `OnInputAsync(query)` вызывается на каждый ввод: отменяет предыдущий поиск, ждёт `debounceMs` (через `Task.Delay` с токеном отмены), затем вызывает `load(query, token)` и записывает результат в `Results`. Результат отменённого поиска не записывается никогда. Пустой или пробельный запрос сразу очищает `Results` и ничего не загружает. Отмена не должна выходить наружу исключением: `OnInputAsync` просто завершается.
starter: |
  public class SearchBox
  {
      public SearchBox(Func<string, CancellationToken, Task<List<string>>> load, int debounceMs)
      {
      }

      public List<string> Results { get; private set; } = new();

      public async Task OnInputAsync(string query)
      {
      }
  }
tests: |
  var calls = new List<string>();
  var box = new SearchBox(async (q, ct) =>
  {
      calls.Add(q);
      await Task.Delay(q.StartsWith("slow") ? 300 : 10, ct);
      return new List<string> { q + "!" };
  }, debounceMs: 40);

  var t1 = box.OnInputAsync("a");
  var t2 = box.OnInputAsync("ab");
  await Task.WhenAll(t1, t2);
  Assert.Equal(new List<string> { "ab" }, calls);
  Assert.Equal(new List<string> { "ab!" }, box.Results);

  var t3 = box.OnInputAsync("slow query");
  await Task.Delay(120);
  var t4 = box.OnInputAsync("fast");
  await Task.WhenAll(t3, t4);
  Assert.Equal(new List<string> { "ab", "slow query", "fast" }, calls);
  Assert.Equal(new List<string> { "fast!" }, box.Results);

  await box.OnInputAsync("   ");
  Assert.Equal(new List<string>(), box.Results);
  Assert.Equal(3, calls.Count);
solution: |
  public class SearchBox
  {
      private readonly Func<string, CancellationToken, Task<List<string>>> _load;
      private readonly int _debounceMs;
      private CancellationTokenSource? _current;

      public SearchBox(Func<string, CancellationToken, Task<List<string>>> load, int debounceMs)
      {
          _load = load;
          _debounceMs = debounceMs;
      }

      public List<string> Results { get; private set; } = new();

      public async Task OnInputAsync(string query)
      {
          _current?.Cancel();
          _current?.Dispose();
          _current = null;

          if (string.IsNullOrWhiteSpace(query))
          {
              Results = new List<string>();
              return;
          }

          var cts = new CancellationTokenSource();
          _current = cts;
          try
          {
              await Task.Delay(_debounceMs, cts.Token);
              var found = await _load(query, cts.Token);
              if (!cts.IsCancellationRequested)
                  Results = found;
          }
          catch (OperationCanceledException)
          {
          }
      }
  }
explain: |
  Каждый ввод отменяет предыдущий источник: если старый поиск ещё в задержке, `Task.Delay` бросит `OperationCanceledException`, и запроса не будет вовсе; если уже грузит — отменится сам запрос. Проверка `IsCancellationRequested` перед записью защищает от загрузчика, который не уважает токен. Отмена ожидаема, поэтому её ловят и молча завершаются. В компоненте после записи `Results` вызывается `StateHasChanged`.
variants:
  - prompt: |
      Допишите класс `SubmitGuard`, защищающий форму от двойной отправки. `SubmitAsync(action)` возвращает `false` и ничего не делает, если отправка уже идёт; иначе ставит `IsSubmitting = true`, выполняет `action`, сбрасывает флаг (даже если `action` бросил исключение — исключение пробрасывается дальше) и возвращает `true`.
    starter: |
      public class SubmitGuard
      {
          public bool IsSubmitting { get; private set; }

          public async Task<bool> SubmitAsync(Func<Task> action)
          {
          }
      }
    tests: |
      var guard = new SubmitGuard();
      int runs = 0;
      var gate = new TaskCompletionSource();
      var first = guard.SubmitAsync(async () => { runs++; await gate.Task; });
      Assert.True(guard.IsSubmitting);
      Assert.False(await guard.SubmitAsync(() => { runs++; return Task.CompletedTask; }));
      gate.SetResult();
      Assert.True(await first);
      Assert.False(guard.IsSubmitting);
      Assert.Equal(1, runs);
      await Assert.ThrowsAsync<InvalidOperationException>(() => guard.SubmitAsync(() => throw new InvalidOperationException()));
      Assert.False(guard.IsSubmitting);
      Assert.True(await guard.SubmitAsync(() => Task.CompletedTask));
    solution: |
      public class SubmitGuard
      {
          public bool IsSubmitting { get; private set; }

          public async Task<bool> SubmitAsync(Func<Task> action)
          {
              if (IsSubmitting)
                  return false;

              IsSubmitting = true;
              try
              {
                  await action();
                  return true;
              }
              finally
              {
                  IsSubmitting = false;
              }
          }
      }
    explain: |
      Флаг ставится до первого `await`, поэтому второй клик, пришедший во время отправки, его уже видит. `finally` сбрасывает флаг и при исключении — иначе кнопка заблокировалась бы навсегда. В разметке: `<button disabled="@guard.IsSubmitting">`. Сервер всё равно защищается ключом идемпотентности.
```

::::

::::traps

- **`@bind` обновляет по `onchange`**; на каждый символ — `@bind:event="oninput"`.
- **`@onchange` вместе с `@bind`** не работает — используйте `@bind:after`.
- **Неверный ввод числа** не меняет значение и не показывает ошибку без `InputNumber`.
- **Свой компонент для `@bind-Value`** — пара `Value` + `ValueChanged`.
- **Без `DataAnnotationsValidator`** атрибуты не проверяются.
- **Клиентская валидация — не защита**: сервер проверяет сам.
- **Загрузка по параметру в `OnInitializedAsync`** не обновится при смене параметра.
- **Живой поиск без отмены** — на экране ответ старого запроса.
- **Флаг «отправляется» без `finally`**.

::::

::::summary

```quiz
id: forms-recall
type: recall
prompt: Что нужно знать о формах и данных в Blazor?
answer: |
  **Привязка:** `@bind` — в обе стороны, по умолчанию на `onchange`; `@bind:event="oninput"`, `@bind:after`, `@bind:format`; неверное число не меняет значение; свой компонент — `Value` + `EventCallback<T> ValueChanged` для `@bind-Value`.
  **Формы:** `EditForm` с `Model` и `EditContext`; `DataAnnotationsValidator` подключает атрибуты (`Required`, `Range`, `Compare`…); `Input*` компоненты; `ValidationMessage`/`ValidationSummary`; `OnValidSubmit`/`OnInvalidSubmit`/`OnSubmit`; сложные правила — `IValidatableObject`, FluentValidation, `ValidationMessageStore` (и для ошибок сервера). Клиентская проверка — для удобства, сервер проверяет сам.
  **Данные:** `HttpClient` + `GetFromJsonAsync`; состояния загрузка/данные/ошибка; загрузка по параметру в `OnParametersSetAsync`; живой поиск — задержка и отмена прошлого запроса; двойная отправка — флаг с `finally` и ключ идемпотентности на сервере.
  **Middle:** формы в статическом SSR — `[SupplyParameterFromForm]`, `FormName`, antiforgery.
```

::::

::::test

```quiz
id: test-bind-two-way
type: choice
part: "Привязка данных"
prompt: "Чем <input @bind=\"name\" /> отличается от <input value=\"@name\" />?"
options:
  - "@bind ещё и записывает ввод пользователя обратно в поле; value — только вывод"
  - "Ничем"
  - "value работает в обе стороны, @bind — в одну"
  - "@bind работает только с числами"
answer: 0
explain: |
  `@bind` — это `value` плюс обработчик события, который присваивает новое значение.
```

```quiz
id: test-bind-format
type: choice
part: "Привязка данных"
prompt: "Как показать дату в поле в формате 2026-03-15?"
options:
  - "@bind=\"date\" @bind:format=\"yyyy-MM-dd\""
  - "@bind=\"date.ToString()\""
  - "@bind:event=\"yyyy-MM-dd\""
  - "value=\"@date\""
answer: 0
explain: |
  `@bind:format` задаёт формат и для вывода, и для разбора ввода.
```

```quiz
id: test-bind-after
type: choice
part: "Привязка данных"
prompt: "Когда вызывается метод из @bind:after?"
options:
  - "После того как новое значение записано в привязанное поле"
  - "До записи значения"
  - "При каждом рендере"
  - "Только при отправке формы"
answer: 0
explain: |
  В методе уже доступно новое значение — удобно для поиска или пересчёта.
```

```quiz
id: test-valuechanged
type: choice
part: "Привязка данных"
prompt: "Дочерний компонент с @bind-Value хочет сообщить новое значение. Что он вызывает?"
options:
  - "ValueChanged.InvokeAsync(newValue)"
  - "Value = newValue"
  - "StateHasChanged()"
  - "OnParametersSet()"
answer: 0
explain: |
  Присваивание собственному параметру затрётся при следующей перерисовке родителя.
```

```quiz
id: test-validator
type: choice
part: "EditForm и валидация"
prompt: "Что делает компонент <ValidationMessage For=\"() => model.Email\" />?"
options:
  - "Показывает ошибки валидации поля Email"
  - "Проверяет поле Email"
  - "Отправляет форму"
  - "Очищает поле"
answer: 0
explain: |
  Проверяет валидатор (`DataAnnotationsValidator` или свой), а `ValidationMessage` только выводит сообщения.
```

```quiz
id: test-input-components
type: choice
part: "EditForm и валидация"
prompt: "Почему внутри EditForm используют InputText, а не обычный <input @bind>?"
options:
  - "InputText сообщает EditContext об изменениях и получает класс invalid при ошибке"
  - "Обычный input внутри формы запрещён"
  - "InputText быстрее"
  - "Разницы нет"
answer: 0
explain: |
  Обычный `input` меняет модель, но `EditContext` не знает, что поле трогали, и подсветки ошибок не будет.
```

```quiz
id: test-server-errors
type: choice
part: "EditForm и валидация"
prompt: "API ответил 409 «email уже занят». Как показать это сообщение под полем Email?"
options:
  - "Добавить сообщение к полю через ValidationMessageStore и вызвать NotifyValidationStateChanged"
  - "Перезагрузить страницу"
  - "Изменить атрибут [Required]"
  - "Показать alert и очистить форму"
answer: 0
explain: |
  `ValidationMessageStore` — хранилище сообщений, привязанное к `EditContext`.
```

```quiz
id: test-shared-model
type: choice
part: "EditForm и валидация"
prompt: "Зачем класс модели с атрибутами валидации кладут в общую библиотеку для Blazor и API?"
options:
  - "Одни и те же правила проверяются и в форме для удобства, и на сервере для защиты, без дублирования"
  - "Чтобы сервер не проверял данные"
  - "Это обязательно для Blazor"
  - "Чтобы модель была быстрее"
answer: 0
explain: |
  Особенно удобно с WebAssembly: и клиент, и сервер — .NET.
```

```quiz
id: test-params-load
type: choice
part: "Загрузка данных и отправка"
prompt: "Страница /orders/{Id} грузит заказ в OnInitializedAsync. При переходе с /orders/1 на /orders/2 заказ не меняется. Почему?"
options:
  - "Компонент переиспользуется, OnInitializedAsync не вызывается снова; загрузку нужно делать в OnParametersSetAsync"
  - "Кэш браузера"
  - "Нужно вызвать StateHasChanged"
  - "Маршрут неверный"
answer: 0
explain: |
  При смене параметра маршрута компонент страницы остаётся тем же, меняются только его параметры.
```

```quiz
id: test-debounce
type: choice
part: "Загрузка данных и отправка"
prompt: "Зачем в живом поиске задержка в 300 мс перед запросом?"
options:
  - "Чтобы не отправлять запрос на каждый символ, а искать после паузы во вводе"
  - "Чтобы сервер успел подготовиться"
  - "Так требует HttpClient"
  - "Чтобы пользователь видел индикатор"
answer: 0
explain: |
  Слово из 8 букв без задержки — 8 запросов, с задержкой — обычно один.
```

```quiz
id: test-disabled
type: choice
part: "Загрузка данных и отправка"
prompt: "Как в разметке заблокировать кнопку на время отправки?"
options:
  - "<button disabled=\"@submitting\">"
  - "<button @disabled>"
  - "<button hidden>"
  - "Это делается только в JavaScript"
answer: 0
explain: |
  Для булева атрибута Blazor добавляет `disabled`, когда значение `true`, и убирает при `false`.
```

```quiz
id: test-wasm-data
type: choice
part: "Загрузка данных и отправка"
prompt: "Компонент Blazor WebAssembly должен показать список заказов из PostgreSQL. Как правильно?"
options:
  - "Вызвать API на сервере через HttpClient; API читает базу"
  - "Подключиться к PostgreSQL из браузера через Npgsql"
  - "Положить строку подключения в appsettings.json клиента"
  - "Хранить заказы в localStorage"
answer: 0
explain: |
  Браузер не должен знать строку подключения, а база не должна быть открыта в интернет.
```

```quiz
id: test-ssr-form-name
type: choice
part: "Загрузка данных и отправка"
level: middle
prompt: "Зачем EditForm на статической странице Blazor нужен параметр FormName?"
options:
  - "По имени сервер понимает, какой форме на странице принадлежит POST, и привязывает данные"
  - "Это заголовок формы"
  - "Для CSS"
  - "Не нужен"
answer: 0
explain: |
  На странице может быть несколько форм, а обработка идёт обычным HTTP-запросом без circuit.
```

```quiz
id: test-antiforgery
type: choice
part: "Загрузка данных и отправка"
level: middle
prompt: "Что защищает форму статического SSR Blazor от CSRF?"
options:
  - "Antiforgery-токен, который EditForm добавляет сам, и middleware UseAntiforgery"
  - "HTTPS"
  - "CORS"
  - "Валидация DataAnnotations"
answer: 0
explain: |
  Без проверки токена чужой сайт мог бы отправить форму от имени вошедшего пользователя.
```

::::
