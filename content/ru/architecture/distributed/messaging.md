---
id: arch.distributed.messaging
title: Брокеры сообщений, RabbitMQ и Kafka
level: junior
tracks: [backend, fullstack]
minutes: 50
order: 2
requires: [arch.distributed.caching]
quickCheck: [why-broker, queue-vs-log, at-least-once, partition-order]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-sync-chain
type: choice
prompt: После оформления заказа API синхронно вызывает почтовый сервис, склад и сервис аналитики. Почтовый сервис лёг. Что увидит покупатель?
options:
  - "Ошибку оформления заказа, хотя сам заказ ни в чём не виноват"
  - "Заказ оформится, а письмо придёт позже"
  - "Ничего, вызовы независимы"
  - "Письмо придёт дважды"
answer: 0
explain: |
  Синхронная цепочка падает, если падает любое звено. Брокер сообщений позволяет оформить заказ сразу, а остальным сервисам обработать событие, когда они смогут.
```

::::

::::part Зачем нужен брокер

### Синхронно и асинхронно

При **синхронном** взаимодействии сервис A вызывает B (HTTP, gRPC) и ждёт ответа. Просто и понятно, но:

- A не работает, если B недоступен;
- время ответа A — сумма времён всех вызовов;
- A знает про всех, кого нужно оповестить.

При **асинхронном** взаимодействии A отправляет **сообщение** в **брокер** и сразу продолжает работу. B, C, D получают сообщение и обрабатывают, когда смогут.

### Что даёт брокер

- **Развязка**: отправитель не знает получателей. Новый подписчик на событие `OrderPlaced` не требует правки сервиса заказов.
- **Устойчивость**: если получатель лежит, сообщения копятся в брокере и будут обработаны после восстановления.
- **Сглаживание пиков**: в распродажу пришло 10 000 заказов за минуту — они ждут в очереди, а обработчик разбирает их в своём темпе.
- **Масштабирование**: несколько экземпляров обработчика делят поток сообщений между собой.

Цена — **сложность**: результат не приходит сразу, появляется **согласованность в конечном счёте** (eventual consistency), сообщения могут прийти дважды или не по порядку, а отладка распределённого потока труднее.

### Команды и события

- **Команда** — просьба сделать что-то, у неё один получатель: `SendEmail`, `ReserveStock`. Имя в повелительном наклонении.
- **Событие** — факт, который уже произошёл, у него может быть сколько угодно подписчиков: `OrderPlaced`, `PaymentFailed`. Имя в прошедшем времени.

Событие нельзя «отклонить» — оно уже произошло. Это помогает правильно проектировать: сервис заказов публикует `OrderPlaced`, а не командует «отправь письмо».

```quiz
id: why-broker
type: choice
prompt: Что даёт брокер сообщений по сравнению с прямым синхронным HTTP-вызовом?
options:
  - "Отправитель не ждёт получателя и не зависит от его доступности: сообщения дождутся обработки в брокере"
  - "Мгновенный ответ от получателя"
  - "Гарантию, что сообщение обработается ровно один раз без усилий"
  - "Отсутствие сетевых вызовов"
answer: 0
explain: |
  Цена — асинхронность: результат не приходит сразу, и данные становятся согласованными в конечном счёте.
variants:
  - prompt: Чем событие отличается от команды?
    options:
      - "Событие — уже произошедший факт с любым числом подписчиков, команда — просьба сделать что-то, адресованная одному получателю"
      - "Это синонимы"
      - "Команда может иметь много получателей, событие — одного"
      - "Событие всегда синхронное"
    explain: |
      `OrderPlaced` — событие, `SendEmail` — команда.
```

```quiz
id: eventual-consistency
type: choice
prompt: Что означает согласованность в конечном счёте (eventual consistency)?
options:
  - "Данные в разных сервисах какое-то время могут расходиться, но после обработки всех сообщений придут к одному состоянию"
  - "Данные всегда одинаковы во всех сервисах"
  - "Данные никогда не совпадают"
  - "Транзакция охватывает все сервисы"
answer: 0
explain: |
  Заказ уже оформлен, а в аналитике его ещё нет — через секунду появится.
```

::::

::::part RabbitMQ и Kafka

### RabbitMQ: очереди

**RabbitMQ** — классический брокер с **очередями**. Отправитель публикует сообщение в **обменник** (exchange), обменник по правилам маршрутизации раскладывает его по **очередям**, получатели читают из очередей.

Типы обменников:

| Тип | Как маршрутизирует |
|---|---|
| direct | по точному ключу маршрутизации |
| fanout | во все привязанные очереди (рассылка) |
| topic | по шаблону ключа: `order.*.created`, `order.#` |
| headers | по заголовкам сообщения |

Получатель подтверждает обработку (**ack**). Пока подтверждения нет, сообщение не удаляется; если получатель упал, сообщение вернётся в очередь и достанется другому. После подтверждения сообщение **удаляется** из очереди.

Несколько получателей одной очереди — **конкурирующие потребители**: каждое сообщение получит только один из них. Так обработку масштабируют.

### Kafka: журнал

**Kafka** устроена иначе. Сообщения пишутся в **топик** — журнал, в который только дописывают. Сообщения **не удаляются** после чтения: хранятся заданный срок (например, 7 дней) или до заданного размера.

Каждый потребитель сам помнит, до какого места прочитал, — **смещение** (offset). Поэтому:

- один и тот же топик могут независимо читать разные сервисы;
- можно **перечитать** историю с начала (новый сервис, исправленная ошибка обработки).

Топик делится на **партиции** — независимые журналы. Сообщения с одинаковым **ключом** (например, `orderId`) всегда попадают в одну партицию, и порядок гарантирован только **внутри партиции**.

**Группа потребителей** (consumer group) — несколько экземпляров одного сервиса. Партиции топика распределяются между ними: каждую партицию в группе читает ровно один экземпляр. Значит, экземпляров больше, чем партиций, — лишние простаивают.

### Что выбрать

| | RabbitMQ | Kafka |
|---|---|---|
| Модель | очереди, сообщение удаляется после обработки | журнал, сообщения хранятся, чтение по смещению |
| Маршрутизация | гибкая (обменники) | по топикам и ключам |
| Перечитать историю | нет | да |
| Порядок | в очереди при одном потребителе | внутри партиции |
| Пропускная способность | высокая | очень высокая (миллионы сообщений в секунду) |
| Типичное применение | задачи, команды, интеграция сервисов | потоки событий, журнал изменений, аналитика |

Упрощённо: нужна **очередь задач** с гибкой маршрутизацией — RabbitMQ; нужен **поток событий**, который читают многие и, возможно, перечитывают, — Kafka. В облаках есть аналоги: Azure Service Bus, Amazon SQS/SNS.

```quiz
id: queue-vs-log
type: choice
prompt: Новый сервис аналитики должен обработать все события заказов за последнюю неделю. С каким брокером это проще?
options:
  - "С Kafka: сообщения хранятся в журнале, и новый потребитель может прочитать топик с начала"
  - "С RabbitMQ: сообщения хранятся после подтверждения"
  - "Ни с каким, брокеры не хранят историю"
  - "Без разницы"
answer: 0
explain: |
  В RabbitMQ подтверждённое сообщение удаляется из очереди. Kafka хранит сообщения заданный срок независимо от чтения.
variants:
  - prompt: Что такое смещение (offset) в Kafka?
    options:
      - "Позиция в партиции, до которой потребитель уже прочитал сообщения"
      - "Задержка доставки сообщения"
      - "Размер сообщения"
      - "Номер брокера в кластере"
    explain: |
      Каждая группа потребителей хранит свои смещения, поэтому разные сервисы читают один топик независимо.
```

```quiz
id: partition-order
type: choice
prompt: Нужно, чтобы события одного заказа (создан, оплачен, отправлен) обрабатывались строго по порядку. Как это сделать в Kafka?
options:
  - "Публиковать их с ключом orderId: сообщения с одним ключом попадают в одну партицию, а внутри партиции порядок сохраняется"
  - "Kafka всегда сохраняет порядок по всему топику"
  - "Отправлять их в разные топики"
  - "Это невозможно"
answer: 0
explain: |
  Порядок между разными партициями не гарантирован, поэтому всё, что должно идти по порядку, отправляют с одним ключом.
variants:
  - prompt: В топике 4 партиции, а в группе потребителей запущено 6 экземпляров сервиса. Сколько из них будут получать сообщения?
    options:
      - "4: каждую партицию в группе читает один экземпляр, двое простаивают"
      - "6: сообщения делятся поровну"
      - "1: читает только лидер"
      - "24"
    explain: |
      Число партиций ограничивает параллелизм группы потребителей.
```

```quiz
id: fanout
type: choice
prompt: Каким типом обменника RabbitMQ разослать одно сообщение во все привязанные очереди?
options:
  - "fanout"
  - "direct"
  - "topic с точным ключом"
  - "Никаким, только по одной очереди"
answer: 0
explain: |
  Fanout игнорирует ключ маршрутизации и копирует сообщение в каждую привязанную очередь.
```

::::

::::part Гарантии доставки

### Три уровня

- **At most once** (не более одного раза) — сообщение может потеряться, но не повторится. Подтверждаем до обработки: упали посередине — сообщение пропало.
- **At least once** (хотя бы один раз) — сообщение не потеряется, но может прийти **повторно**. Подтверждаем после обработки: упали после обработки, но до подтверждения — получим сообщение снова.
- **Exactly once** (ровно один раз) — в распределённой системе в общем случае не достижимо одними средствами брокера. На практике его **имитируют**: at least once плюс **идемпотентная** обработка.

Стандартный выбор — **at least once**, поэтому любой обработчик должен быть готов к дублям.

### Идемпотентный обработчик

Идемпотентность — повторная обработка того же сообщения не меняет результат. Способы:

- хранить идентификаторы обработанных сообщений (таблица `processed_messages` с уникальным ключом) и пропускать повторы — в той же транзакции, что и изменения;
- делать операции естественно идемпотентными: «установить статус Paid», а не «прибавить 100 к балансу»;
- проверять версию или состояние: «если заказ уже оплачен — ничего не делать».

```csharp
public async Task Handle(OrderPaid message)
{
    await using var tx = await db.Database.BeginTransactionAsync();
    if (await db.ProcessedMessages.AnyAsync(m => m.Id == message.MessageId))
        return;  // дубль — пропускаем

    var order = await db.Orders.FindAsync(message.OrderId);
    order!.MarkPaid();
    db.ProcessedMessages.Add(new ProcessedMessage(message.MessageId));
    await db.SaveChangesAsync();
    await tx.CommitAsync();
}
```

### Ошибки обработки

Сообщение, которое не удаётся обработать (испорченные данные, ошибка в коде), не должно бесконечно возвращаться в очередь и блокировать остальные. После нескольких попыток его отправляют в **очередь недоставленных сообщений** (dead letter queue, DLQ), откуда его разбирают вручную или переотправляют после исправления.

Временные ошибки (база недоступна) повторяют с паузой, постоянные (неверный формат) — сразу в DLQ.

### Формат сообщений

Сообщение — контракт между сервисами. Изменения делают **обратно совместимыми**: добавлять необязательные поля можно, удалять и переименовывать — нет (старые потребители сломаются). Удобно класть в сообщение идентификатор (`MessageId`), время, тип и версию схемы.

### В .NET

Клиенты: `RabbitMQ.Client`, `Confluent.Kafka`. Над ними часто используют библиотеки **MassTransit** или **NServiceBus**: они берут на себя сериализацию, повторы, DLQ, outbox и позволяют сменить брокер почти без правки кода. Обработчик сообщений обычно живёт в фоновом сервисе (`BackgroundService`).

:::level middle

### Двойная запись

Сервис сохраняет заказ в базу и публикует `OrderPlaced` в брокер. Это **две разные системы**, общей транзакции нет: сохранили заказ, а публикация не удалась — событие потеряно; опубликовали, а коммит упал — событие о несуществующем заказе. Решение — **transactional outbox**: событие пишется в таблицу `outbox` в той же транзакции, что и заказ, а отдельный процесс читает таблицу и публикует в брокер (at least once — значит, потребители идемпотентны).

### Ребалансировка в Kafka

Когда экземпляр группы потребителей добавляется или падает, партиции перераспределяются (rebalance). Сообщения, обработанные, но не зафиксированные (offset не закоммичен), будут прочитаны новым владельцем партиции повторно — ещё одна причина для идемпотентности. Коммит смещения после обработки даёт at least once, до обработки — at most once.

```quiz
id: dual-write
type: choice
prompt: Сервис сохраняет заказ в PostgreSQL и сразу публикует событие в Kafka. В чём проблема?
options:
  - "Нет общей транзакции: одно из действий может выполниться без другого, и событие потеряется или окажется ложным"
  - "Kafka не поддерживает события заказов"
  - "PostgreSQL блокирует Kafka"
  - "Никакой проблемы нет"
answer: 0
explain: |
  Это проблема двойной записи. Её решают таблицей outbox в той же транзакции и отдельной публикацией.
```

:::

```quiz
id: at-least-once
type: choice
prompt: Брокер работает в режиме at least once. Что обязательно должен уметь обработчик?
options:
  - "Безопасно обрабатывать дубли — быть идемпотентным"
  - "Обрабатывать сообщения строго по одному в день"
  - "Подтверждать сообщение до обработки"
  - "Ничего особенного"
answer: 0
explain: |
  Если обработчик упал после обработки, но до подтверждения, сообщение придёт снова.
variants:
  - prompt: Когда обработчик подтверждает сообщение ДО его обработки, какая гарантия получается?
    options:
      - "At most once: при падении во время обработки сообщение потеряется"
      - "At least once"
      - "Exactly once"
      - "Никакой разницы с подтверждением после"
    explain: |
      Брокер уже удалил подтверждённое сообщение, повторной доставки не будет.
```

```quiz
id: dlq
type: choice
prompt: Сообщение с испорченными данными каждый раз роняет обработчик и возвращается в очередь. Что делать?
options:
  - "После нескольких попыток переложить его в очередь недоставленных сообщений (DLQ) и разобрать отдельно"
  - "Повторять бесконечно"
  - "Остановить обработчик"
  - "Удалить очередь"
answer: 0
explain: |
  Иначе одно «ядовитое» сообщение блокирует или замедляет обработку всех остальных.
```

```quiz
id: contract-change
type: choice
prompt: Какое изменение формата сообщения безопасно для существующих потребителей?
options:
  - "Добавить новое необязательное поле"
  - "Переименовать поле"
  - "Удалить поле"
  - "Изменить тип поля с числа на строку"
answer: 0
explain: |
  Старые потребители просто проигнорируют неизвестное поле. Остальные изменения их сломают.
```

::::

::::practice

```quiz
id: idempotent-task
type: code
lang: csharp
prompt: |
  Допишите `PaymentHandler` — идемпотентный обработчик сообщений об оплате при доставке at least once. Сообщение: `PaymentReceived(Guid MessageId, int AccountId, decimal Amount)`. `Handle(msg)`: если сообщение с таким `MessageId` уже обработано — вернуть `false` и ничего не менять; иначе прибавить `Amount` к балансу счёта (новый счёт начинается с 0), запомнить id и вернуть `true`. Сумма `<= 0` — `ArgumentOutOfRangeException`, и такое сообщение не считается обработанным. `Balance(accountId)` — текущий баланс (0 для неизвестного счёта). `Processed` — число обработанных сообщений.
starter: |
  public record PaymentReceived(Guid MessageId, int AccountId, decimal Amount);

  public class PaymentHandler
  {
      public int Processed => throw new NotImplementedException();

      public bool Handle(PaymentReceived msg)
      {
      }

      public decimal Balance(int accountId)
      {
      }
  }
tests: |
  var handler = new PaymentHandler();
  var m1 = new PaymentReceived(Guid.NewGuid(), 1, 100m);
  var m2 = new PaymentReceived(Guid.NewGuid(), 1, 50m);
  var m3 = new PaymentReceived(Guid.NewGuid(), 2, 70m);

  Assert.True(handler.Handle(m1));
  Assert.False(handler.Handle(m1));
  Assert.True(handler.Handle(m2));
  Assert.False(handler.Handle(m2 with { }));
  Assert.True(handler.Handle(m3));
  Assert.Equal(150m, handler.Balance(1));
  Assert.Equal(70m, handler.Balance(2));
  Assert.Equal(0m, handler.Balance(3));
  Assert.Equal(3, handler.Processed);

  var bad = new PaymentReceived(Guid.NewGuid(), 1, 0m);
  Assert.Throws<ArgumentOutOfRangeException>(() => handler.Handle(bad));
  Assert.Equal(3, handler.Processed);
  Assert.Equal(150m, handler.Balance(1));
solution: |
  public record PaymentReceived(Guid MessageId, int AccountId, decimal Amount);

  public class PaymentHandler
  {
      private readonly HashSet<Guid> _processed = new();
      private readonly Dictionary<int, decimal> _balances = new();

      public int Processed => _processed.Count;

      public bool Handle(PaymentReceived msg)
      {
          if (_processed.Contains(msg.MessageId)) return false;
          if (msg.Amount <= 0) throw new ArgumentOutOfRangeException(nameof(msg), "Amount must be positive");

          _balances[msg.AccountId] = Balance(msg.AccountId) + msg.Amount;
          _processed.Add(msg.MessageId);
          return true;
      }

      public decimal Balance(int accountId) => _balances.GetValueOrDefault(accountId);
  }
explain: |
  «Прибавить к балансу» — не идемпотентная операция, поэтому защищаемся идентификатором сообщения. В реальном сервисе `processed` — таблица с уникальным ключом, и запись в неё делается в одной транзакции с изменением баланса: иначе сбой между двумя шагами снова даст дубль или потерю.
variants:
  - prompt: |
      Допишите `ConsumerGroup` — распределение партиций Kafka между экземплярами группы потребителей. Конструктор получает число партиций (от 0 до N-1). `Join(member)` и `Leave(member)` меняют состав группы (повторный `Join` того же экземпляра ничего не меняет). После каждого изменения партиции перераспределяются: экземпляры сортируются по имени (Ordinal), партиции раздаются по кругу (партиция `p` — экземпляру с индексом `p % count`). `Assignment(member)` — список партиций экземпляра по возрастанию (пустой, если экземпляра нет или ему не досталось). `Owner(partition)` — имя владельца или `null`, если в группе никого нет. `Rebalances` — сколько раз состав группы реально менялся.
    starter: |
      public class ConsumerGroup
      {
          public ConsumerGroup(int partitions)
          {
          }

          public int Rebalances { get; private set; }

          public void Join(string member)
          {
          }

          public void Leave(string member)
          {
          }

          public List<int> Assignment(string member)
          {
          }

          public string? Owner(int partition)
          {
          }
      }
    tests: |
      var group = new ConsumerGroup(4);
      Assert.Null(group.Owner(0));
      group.Join("b");
      Assert.Equal(new List<int> { 0, 1, 2, 3 }, group.Assignment("b"));
      group.Join("a");
      group.Join("a");
      Assert.Equal(2, group.Rebalances);
      Assert.Equal(new List<int> { 0, 2 }, group.Assignment("a"));
      Assert.Equal(new List<int> { 1, 3 }, group.Assignment("b"));

      group.Join("c");
      group.Join("d");
      group.Join("e");
      Assert.Equal(new List<int>(), group.Assignment("e"));
      Assert.Equal("d", group.Owner(3));

      group.Leave("a");
      Assert.Equal("b", group.Owner(0));
      Assert.Equal(new List<int> { 3 }, group.Assignment("e"));
      group.Leave("zzz");
      Assert.Equal(6, group.Rebalances);
    solution: |
      public class ConsumerGroup
      {
          private readonly int _partitions;
          private readonly SortedSet<string> _members = new(StringComparer.Ordinal);
          private string?[] _owners;

          public ConsumerGroup(int partitions)
          {
              _partitions = partitions;
              _owners = new string?[partitions];
          }

          public int Rebalances { get; private set; }

          public void Join(string member)
          {
              if (_members.Add(member)) Rebalance();
          }

          public void Leave(string member)
          {
              if (_members.Remove(member)) Rebalance();
          }

          private void Rebalance()
          {
              Rebalances++;
              var list = _members.ToList();
              _owners = new string?[_partitions];
              if (list.Count == 0) return;
              for (int p = 0; p < _partitions; p++)
                  _owners[p] = list[p % list.Count];
          }

          public List<int> Assignment(string member) =>
              Enumerable.Range(0, _partitions).Where(p => _owners[p] == member).ToList();

          public string? Owner(int partition) => _owners[partition];
      }
    explain: |
      Пятый экземпляр при четырёх партициях простаивает: каждую партицию в группе читает один потребитель. Поэтому число партиций задают с запасом — оно ограничивает параллелизм. При каждой ребалансировке владельцы партиций меняются, и необработанные до конца сообщения достанутся новому владельцу повторно.
```

```quiz
id: retry-dlq-task
type: code
lang: csharp
prompt: |
  Допишите `QueueWorker` — обработку очереди с повторами и очередью недоставленных сообщений. Сообщение: `Message(string Id, string Body)`. Конструктор получает обработчик `Action<Message>` и `maxAttempts`. `Enqueue(msg)` ставит сообщение в конец очереди. `ProcessAll()` разбирает очередь, пока она не опустеет: берёт сообщение из начала и вызывает обработчик; успех — в `Done`. При исключении: если это `FormatException` (постоянная ошибка) — сразу в `DeadLetters`; иначе, если попыток для этого сообщения стало `maxAttempts`, — в `DeadLetters`, а если меньше — в **конец** очереди. `Attempts(id)` — сколько раз обработчик вызывался для сообщения.
starter: |
  public record Message(string Id, string Body);

  public class QueueWorker
  {
      public List<string> Done { get; } = new();
      public List<string> DeadLetters { get; } = new();

      public QueueWorker(Action<Message> handler, int maxAttempts)
      {
      }

      public void Enqueue(Message msg)
      {
      }

      public void ProcessAll()
      {
      }

      public int Attempts(string id)
      {
      }
  }
tests: |
  int flaky = 0;
  var worker = new QueueWorker(m =>
  {
      if (m.Body == "bad json") throw new FormatException();
      if (m.Body == "flaky" && ++flaky < 3) throw new TimeoutException();
      if (m.Body == "down") throw new TimeoutException();
  }, maxAttempts: 3);

  worker.Enqueue(new Message("1", "ok"));
  worker.Enqueue(new Message("2", "flaky"));
  worker.Enqueue(new Message("3", "bad json"));
  worker.Enqueue(new Message("4", "down"));
  worker.Enqueue(new Message("5", "ok"));
  worker.ProcessAll();

  Assert.Equal(new List<string> { "1", "5", "2" }, worker.Done);
  Assert.Equal(new List<string> { "3", "4" }, worker.DeadLetters);
  Assert.Equal(3, worker.Attempts("2"));
  Assert.Equal(1, worker.Attempts("3"));
  Assert.Equal(3, worker.Attempts("4"));
  Assert.Equal(0, worker.Attempts("nope"));
solution: |
  public record Message(string Id, string Body);

  public class QueueWorker
  {
      private readonly Action<Message> _handler;
      private readonly int _maxAttempts;
      private readonly Queue<Message> _queue = new();
      private readonly Dictionary<string, int> _attempts = new();

      public List<string> Done { get; } = new();
      public List<string> DeadLetters { get; } = new();

      public QueueWorker(Action<Message> handler, int maxAttempts)
      {
          _handler = handler;
          _maxAttempts = maxAttempts;
      }

      public void Enqueue(Message msg) => _queue.Enqueue(msg);

      public void ProcessAll()
      {
          while (_queue.TryDequeue(out var msg))
          {
              var attempt = Attempts(msg.Id) + 1;
              _attempts[msg.Id] = attempt;
              try
              {
                  _handler(msg);
                  Done.Add(msg.Id);
              }
              catch (FormatException)
              {
                  DeadLetters.Add(msg.Id);
              }
              catch (Exception)
              {
                  if (attempt >= _maxAttempts) DeadLetters.Add(msg.Id);
                  else _queue.Enqueue(msg);
              }
          }
      }

      public int Attempts(string id) => _attempts.GetValueOrDefault(id);
  }
explain: |
  Сообщение с временной ошибкой уходит в конец очереди и не задерживает остальные — поэтому `5` обработано раньше `2`. Постоянную ошибку повторять бессмысленно, она сразу идёт в DLQ. Заметьте, что повтор в конец очереди нарушает порядок: если он важен, повторяют на месте с паузой.
variants:
  - prompt: |
      Допишите `TopicRouter` — маршрутизацию как у обменника RabbitMQ типа `topic`. Ключ и шаблон — слова через точку. В шаблоне `*` заменяет ровно одно слово, `#` — ноль или больше слов. `Bind(queue, pattern)` привязывает очередь к шаблону (очередь может иметь несколько привязок). `Route(key)` — очереди, в которые попадёт сообщение, без повторов, по алфавиту (Ordinal).
    starter: |
      public class TopicRouter
      {
          public void Bind(string queue, string pattern)
          {
          }

          public List<string> Route(string key)
          {
          }

          public static bool Matches(string pattern, string key)
          {
          }
      }
    tests: |
      Assert.True(TopicRouter.Matches("order.*.created", "order.eu.created"));
      Assert.False(TopicRouter.Matches("order.*.created", "order.created"));
      Assert.True(TopicRouter.Matches("order.#", "order"));
      Assert.True(TopicRouter.Matches("order.#", "order.eu.paid"));
      Assert.True(TopicRouter.Matches("#.paid", "order.eu.paid"));
      Assert.True(TopicRouter.Matches("#", "anything.at.all"));
      Assert.False(TopicRouter.Matches("order.*", "order.eu.paid"));
      Assert.True(TopicRouter.Matches("a.#.z", "a.z"));
      Assert.True(TopicRouter.Matches("a.#.z", "a.b.c.z"));
      Assert.False(TopicRouter.Matches("a.#.z", "a.b.c"));

      var router = new TopicRouter();
      router.Bind("emails", "order.*.created");
      router.Bind("audit", "#");
      router.Bind("billing", "order.#.paid");
      router.Bind("billing", "refund.*");
      Assert.Equal(new List<string> { "audit", "billing" }, router.Route("order.eu.paid"));
      Assert.Equal(new List<string> { "audit", "emails" }, router.Route("order.us.created"));
      Assert.Equal(new List<string> { "audit", "billing" }, router.Route("refund.42"));
    solution: |
      public class TopicRouter
      {
          private readonly List<(string Queue, string Pattern)> _bindings = new();

          public void Bind(string queue, string pattern) => _bindings.Add((queue, pattern));

          public List<string> Route(string key) =>
              _bindings
                  .Where(b => Matches(b.Pattern, key))
                  .Select(b => b.Queue)
                  .Distinct()
                  .OrderBy(q => q, StringComparer.Ordinal)
                  .ToList();

          public static bool Matches(string pattern, string key) =>
              Match(pattern.Split('.'), 0, key.Split('.'), 0);

          private static bool Match(string[] p, int i, string[] k, int j)
          {
              if (i == p.Length) return j == k.Length;
              if (p[i] == "#")
              {
                  for (int skip = j; skip <= k.Length; skip++)
                      if (Match(p, i + 1, k, skip)) return true;
                  return false;
              }
              if (j == k.Length) return false;
              return (p[i] == "*" || p[i] == k[j]) && Match(p, i + 1, k, j + 1);
          }
      }
    explain: |
      `#` пробует поглотить 0, 1, 2… слов — это перебор с возвратом. Такая маршрутизация позволяет подписаться на «все оплаты в любом регионе» одним шаблоном, не перечисляя ключи.
```

::::

::::traps

- **Брокер не делает систему проще**: появляется асинхронность и согласованность в конечном счёте.
- **Событие — факт в прошедшем времени, команда — просьба одному получателю.**
- **RabbitMQ удаляет подтверждённое сообщение, Kafka хранит журнал.**
- **Порядок в Kafka — только внутри партиции**: что должно идти по порядку — с одним ключом.
- **Экземпляров больше, чем партиций, — лишние простаивают.**
- **At least once — стандарт, значит обработчики идемпотентны.**
- **«Ядовитые» сообщения — в DLQ**, а не бесконечные повторы.
- **Сохранить в базу и опубликовать — двойная запись**: решается outbox.

::::

::::summary

```quiz
id: messaging-recall
type: recall
prompt: Что нужно знать о брокерах сообщений, RabbitMQ и Kafka?
answer: |
  **Зачем:** асинхронность, развязка, устойчивость к падению получателей, сглаживание пиков, масштабирование. Цена — eventual consistency, дубли, сложная отладка.
  **Команды и события:** команда — одному получателю, событие — факт для любых подписчиков.
  **RabbitMQ:** обменники (direct, fanout, topic, headers) → очереди; ack после обработки; подтверждённое удаляется; конкурирующие потребители.
  **Kafka:** топик — журнал, сообщения хранятся по сроку; offset у каждой группы; перечитать историю; партиции, ключ → партиция, порядок только внутри партиции; consumer group: партиция — одному экземпляру.
  **Гарантии:** at most once (ack до), at least once (ack после, дубли), exactly once — at least once + идемпотентность (таблица обработанных id в той же транзакции).
  **Ошибки:** повторы для временных, DLQ для ядовитых; совместимые изменения контракта (только добавлять необязательные поля).
  **.NET:** RabbitMQ.Client, Confluent.Kafka, MassTransit/NServiceBus, обработчики в BackgroundService.
  **Middle:** двойная запись → transactional outbox; ребалансировка и коммит смещений.
```

::::

::::test

```quiz
id: test-sync-latency
type: choice
part: "Зачем нужен брокер"
prompt: Сервис синхронно вызывает три сервиса по очереди, каждый отвечает за 200 мс. Сколько как минимум займёт ответ?
options:
  - "600 мс: время ответа — сумма вызовов"
  - "200 мс"
  - "0 мс"
  - "66 мс"
answer: 0
explain: |
  Асинхронная публикация события заняла бы миллисекунды, а обработка шла бы параллельно.
```

```quiz
id: test-peak
type: choice
part: "Зачем нужен брокер"
prompt: В распродажу пришло в 20 раз больше заказов, чем обычно. Как помогает очередь?
options:
  - "Заказы копятся в очереди, и обработчик разбирает их в своём темпе, не падая от нагрузки"
  - "Очередь отклоняет лишние заказы"
  - "Очередь ускоряет обработчик в 20 раз"
  - "Никак"
answer: 0
explain: |
  Очередь сглаживает пики. При необходимости запускают больше экземпляров обработчика.
```

```quiz
id: test-event-name
type: choice
part: "Зачем нужен брокер"
prompt: Какое имя правильно для события?
options:
  - "OrderPlaced"
  - "PlaceOrder"
  - "SendEmail"
  - "DoPayment"
answer: 0
explain: |
  Событие — уже произошедший факт, имя в прошедшем времени. Повелительные имена — у команд.
```

```quiz
id: test-competing
type: choice
part: "RabbitMQ и Kafka"
prompt: Три экземпляра обработчика читают одну очередь RabbitMQ. Сколько из них получат каждое сообщение?
options:
  - "Один: это конкурирующие потребители, они делят поток сообщений"
  - "Все три"
  - "Два"
  - "Ни один"
answer: 0
explain: |
  Чтобы сообщение получили все, каждому нужна своя очередь, привязанная к fanout-обменнику.
```

```quiz
id: test-ack
type: choice
part: "RabbitMQ и Kafka"
prompt: Обработчик получил сообщение из RabbitMQ и упал, не подтвердив его. Что будет с сообщением?
options:
  - "Вернётся в очередь и будет доставлено снова"
  - "Потеряется"
  - "Попадёт в Kafka"
  - "Останется заблокированным навсегда"
answer: 0
explain: |
  Неподтверждённое сообщение брокер считает необработанным.
```

```quiz
id: test-kafka-retention
type: choice
part: "RabbitMQ и Kafka"
prompt: Когда Kafka удаляет сообщения из топика?
options:
  - "По истечении срока хранения или при превышении размера, независимо от того, прочитаны ли они"
  - "Сразу после прочтения"
  - "Никогда"
  - "Когда все группы подтвердят"
answer: 0
explain: |
  Поэтому разные группы читают топик независимо и могут перечитать историю.
```

```quiz
id: test-topic-pattern
type: choice
part: "RabbitMQ и Kafka"
prompt: Очередь привязана к topic-обменнику по шаблону order.*. Попадёт ли в неё сообщение с ключом order.eu.paid?
options:
  - "Нет: * заменяет ровно одно слово, а здесь их два"
  - "Да"
  - "Только если очередь пуста"
  - "Да, но с задержкой"
answer: 0
explain: |
  Для любого числа слов используется `#`: `order.#`.
```

```quiz
id: test-exactly-once
type: choice
part: "Гарантии доставки"
prompt: Как на практике добиваются эффекта «ровно один раз»?
options:
  - "Доставка at least once плюс идемпотентная обработка"
  - "Настройкой брокера, больше ничего не нужно"
  - "Подтверждением до обработки"
  - "Это невозможно даже приблизительно"
answer: 0
explain: |
  Дубль доставки допускается, но повторная обработка ничего не меняет.
```

```quiz
id: test-idempotent-op
type: choice
part: "Гарантии доставки"
prompt: Какая операция идемпотентна сама по себе?
options:
  - "Установить статус заказа в Paid"
  - "Прибавить 100 к балансу"
  - "Добавить строку в журнал"
  - "Увеличить счётчик просмотров"
answer: 0
explain: |
  Повторная установка того же статуса ничего не меняет. Остальные при повторе изменят результат.
```

```quiz
id: test-processed-tx
type: choice
part: "Гарантии доставки"
prompt: Почему запись id обработанного сообщения делают в той же транзакции, что и изменение данных?
options:
  - "Иначе сбой между двумя шагами даст либо повторную обработку, либо пропуск"
  - "Так быстрее"
  - "Этого требует RabbitMQ"
  - "Нет причины"
answer: 0
explain: |
  Транзакция делает оба изменения атомарными.
```

```quiz
id: test-masstransit
type: choice
part: "Гарантии доставки"
prompt: Что берёт на себя библиотека вроде MassTransit?
options:
  - "Сериализацию, повторы, DLQ, outbox и абстракцию над конкретным брокером"
  - "Хранение данных вместо базы"
  - "Балансировку HTTP-запросов"
  - "Кэширование ответов"
answer: 0
explain: |
  Поэтому смена RabbitMQ на Azure Service Bus почти не затрагивает код обработчиков.
```

```quiz
id: test-outbox
type: choice
part: "Гарантии доставки"
level: middle
prompt: Как устроен transactional outbox?
options:
  - "Событие пишется в таблицу outbox в той же транзакции, что и данные, а отдельный процесс публикует его в брокер"
  - "Событие публикуется до сохранения данных"
  - "Брокер сам пишет в базу"
  - "Используется распределённая транзакция между базой и брокером"
answer: 0
explain: |
  Либо сохранятся и данные, и событие, либо ничего. Публикация потом идёт at least once.
```

```quiz
id: test-offset-commit
type: choice
part: "Гарантии доставки"
level: middle
prompt: Потребитель Kafka коммитит смещение после обработки сообщения. Какая это гарантия?
options:
  - "At least once: при падении до коммита сообщение будет прочитано снова"
  - "At most once"
  - "Exactly once без усилий"
  - "Никакой"
answer: 0
explain: |
  Коммит до обработки дал бы at most once.
```

::::
