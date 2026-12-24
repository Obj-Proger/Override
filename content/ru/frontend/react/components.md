---
id: fe.react.components
title: React, компоненты и состояние
level: junior
tracks: [frontend, fullstack]
minutes: 50
order: 1
requires: [fe.ts.generics]
quickCheck: [jsx-compile, state-batching, list-keys, controlled-input]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-manual-dom
type: choice
prompt: Счётчик товаров в корзине показан в шапке, в боковой панели и на кнопке оформления. При обычной работе с DOM, как в чистом JavaScript, что нужно сделать при добавлении товара?
options:
  - "Найти и обновить вручную все три места; забыли одно — интерфейс показывает разное"
  - "Ничего, браузер обновит сам"
  - "Перезагрузить страницу"
  - "Обновить только переменную"
answer: 0
explain: |
  React решает именно это: интерфейс описывают как функцию от данных, и при изменении данных библиотека сама обновляет все места.
```

::::

::::part JSX и компоненты

### Идея React

**React** — библиотека для построения интерфейса из **компонентов**. Главная мысль: интерфейс — это **функция от состояния**. Вы описываете, **что** должно быть на экране при текущих данных, а React сам решает, **как** изменить DOM.

```tsx
function Greeting({ name }: { name: string }) {
  return <h1>Привет, {name}!</h1>;
}
```

Когда данные меняются, React снова вызывает компонент, получает новое описание и сравнивает его с предыдущим (**согласование**, reconciliation). В настоящий DOM попадают только отличия. Описание интерфейса в памяти иногда называют **виртуальным DOM**.

### JSX

JSX — разметка внутри JavaScript. Это не HTML, а сокращённая запись вызова функции:

```tsx
const element = <button className="primary" onClick={save}>Сохранить</button>;
// компилируется в:
const same = React.createElement("button", { className: "primary", onClick: save }, "Сохранить");
```

Результат — обычный объект с описанием элемента. Правила JSX:

- выражение JavaScript — в фигурных скобках: `{user.name}`, `{items.length > 0 ? "есть" : "пусто"}`;
- атрибуты в camelCase: `className` вместо `class`, `htmlFor` вместо `for`, `onClick`, `tabIndex`;
- `style` — объект: `style={{ marginTop: 8 }}`;
- компонент возвращает **один** корневой элемент; несколько оборачивают во **фрагмент** `<>...</>`;
- тег с маленькой буквы — HTML-элемент (`<div>`), с большой — компонент (`<UserCard>`);
- строки в `{}` **экранируются**: `{"<script>"}` покажется как текст, поэтому XSS через обычный вывод невозможен. Вставить HTML можно только явно — через `dangerouslySetInnerHTML`.

### Компоненты и props

Компонент — функция, которая принимает объект **props** и возвращает JSX.

```tsx
interface UserCardProps {
  name: string;
  role?: "admin" | "user";
  children?: React.ReactNode;  // вложенное содержимое
}

function UserCard({ name, role = "user", children }: UserCardProps) {
  return (
    <div className="card">
      <h2>{name}</h2>
      {role === "admin" && <span className="badge">админ</span>}
      {children}
    </div>
  );
}

<UserCard name="Аня" role="admin"><p>Отдел продаж</p></UserCard>
```

- props **только для чтения**: компонент не меняет их, а получает новые от родителя;
- данные текут **сверху вниз**: родитель передаёт props детям;
- `children` — всё, что написано между открывающим и закрывающим тегом;
- компонент должен быть **чистым**: при одних и тех же props и состоянии — один и тот же результат, без побочных эффектов во время отрисовки.

### Условная отрисовка

```tsx
{isLoading ? <Spinner /> : <List items={items} />}
{error && <p className="error">{error}</p>}
{count > 0 && <Badge count={count} />}
```

Ловушка: `{count && <Badge />}` при `count === 0` покажет **«0»** — React не рисует `false`, `null` и `undefined`, но число 0 рисует. Условие делают логическим: `count > 0 &&`.

```quiz
id: jsx-compile
type: choice
prompt: "Во что компилируется JSX <Button kind=\"primary\">ОК</Button>?"
options:
  - "В вызов React.createElement(Button, { kind: \"primary\" }, \"ОК\"), который возвращает объект-описание"
  - "В HTML-строку"
  - "В вызов document.createElement"
  - "В класс Button"
answer: 0
explain: |
  JSX — сокращённая запись вызова функции. Новые версии React используют функцию `jsx` из `react/jsx-runtime`, но смысл тот же: получается объект, а не DOM-узел.
variants:
  - prompt: "Почему компонент нужно называть с большой буквы: <UserCard />, а не <userCard />?"
    options:
      - "Тег с маленькой буквы считается HTML-элементом и передаётся строкой \"userCard\", а не функцией компонента"
      - "Это соглашение, на работу не влияет"
      - "Иначе не работает TypeScript"
      - "Маленькие буквы зарезервированы для хуков"
    explain: |
      `<userCard />` станет `createElement("userCard")` — неизвестный HTML-тег.
```

```quiz
id: zero-render
type: choice
prompt: "Компонент возвращает <div>{items.length && <List items={items} />}</div>. Что увидит пользователь при пустом массиве?"
options:
  - "Цифру 0: React не рисует false, null и undefined, а число 0 рисует"
  - "Пустой div"
  - "Ошибку"
  - "Пустой список"
answer: 0
explain: |
  `0 && ...` возвращает 0. Пишут `items.length > 0 && ...` или тернарный оператор.
```

```quiz
id: jsx-escape
type: choice
prompt: "Комментарий пользователя выводится как <p>{comment.text}</p>, а в тексте <img src=x onerror=alert(1)>. Что произойдёт?"
options:
  - "Текст покажется как есть, с угловыми скобками: React экранирует строки"
  - "Выполнится alert"
  - "Комментарий не покажется"
  - "React выбросит ошибку"
answer: 0
explain: |
  Опасно только `dangerouslySetInnerHTML` и подстановка в `href` адресов вида `javascript:`.
```

::::

::::part Состояние и события

### useState

Props приходят от родителя, а **состояние** компонент хранит сам. Изменение состояния — единственный правильный способ перерисовать компонент.

```tsx
import { useState } from "react";

function Counter() {
  const [count, setCount] = useState(0);
  return <button onClick={() => setCount(count + 1)}>Нажато {count} раз</button>;
}
```

`useState(начальное)` возвращает пару: текущее значение и функцию-сеттер. Вызов сеттера **планирует** новую отрисовку: React вызовет `Counter` снова, и `count` будет новым.

### Состояние — снимок

Внутри одной отрисовки `count` — **константа**. Сеттер не меняет переменную сразу:

```tsx
function handleClick() {
  setCount(count + 1);
  setCount(count + 1);
  setCount(count + 1);
  console.log(count);  // старое значение
}
// итог: +1, а не +3 — все три вызова видели одно и то же count
```

Несколько вызовов сеттеров в одном обработчике React **группирует** (batching) в одну перерисовку. Если новое значение зависит от предыдущего, передают **функцию**:

```tsx
setCount(c => c + 1);
setCount(c => c + 1);  // получит результат предыдущего обновления — итог +2
```

### Неизменяемость

React сравнивает старое и новое состояние **по ссылке** (`Object.is`). Изменить объект на месте — React не увидит изменений:

```tsx
const [user, setUser] = useState({ name: "Аня", age: 25 });

user.age = 26; setUser(user);   // неверно: та же ссылка, перерисовки не будет
setUser({ ...user, age: 26 });  // верно: новый объект

const [items, setItems] = useState<string[]>([]);
setItems([...items, "новый"]);                    // добавить
setItems(items.filter(i => i !== "старый"));      // удалить
setItems(items.map(i => (i === "a" ? "b" : i)));  // заменить
```

### События

```tsx
<button onClick={handleSave}>Сохранить</button>           // передаём функцию
<button onClick={() => remove(item.id)}>Удалить</button>  // с аргументом — через стрелку
<button onClick={handleSave()}>Сохранить</button>         // ошибка: вызовется при отрисовке
```

Обработчик получает объект события (`event.preventDefault()`, `event.target`), как в DOM.

### Подъём состояния

Если двум компонентам нужны одни данные, состояние **поднимают** в ближайшего общего родителя и передают вниз через props, а изменения — через функции-колбэки:

```tsx
function Shop() {
  const [cart, setCart] = useState<Product[]>([]);
  return (
    <>
      <Catalog onAdd={p => setCart(c => [...c, p])} />
      <CartBadge count={cart.length} />
    </>
  );
}
```

У каждого значения один **источник истины**. Производные данные (сумма, отфильтрованный список) не хранят в отдельном состоянии, а **вычисляют** при отрисовке.

```quiz
id: state-batching
type: choice
prompt: "count равно 0. В обработчике клика: setCount(count + 1); setCount(count + 1); setCount(count + 1). Чему будет равен count после перерисовки?"
options:
  - "1: все три вызова использовали значение count из текущей отрисовки, то есть 0"
  - "3"
  - "0"
  - "Будет три перерисовки: 1, 2, 3"
answer: 0
explain: |
  Состояние внутри отрисовки — снимок. Чтобы получить 3, передают функцию: `setCount(c => c + 1)`.
variants:
  - prompt: "count равно 0. В обработчике клика: setCount(c => c + 1); setCount(c => c + 1); setCount(c => c + 1). Чему будет равен count после перерисовки?"
    options:
      - "3: каждая функция получает результат предыдущего обновления"
      - "1"
      - "0"
      - "Будет три перерисовки: 1, 2, 3"
    explain: |
      Функциональные обновления выстраиваются в очередь, а перерисовка всё равно одна.
```

```quiz
id: mutate-state
type: choice
prompt: "Код: const [todos, setTodos] = useState(list); ... todos.push(newTodo); setTodos(todos); Почему список на экране не обновился?"
options:
  - "Массив изменён на месте, ссылка та же; React сравнивает по ссылке и не видит изменений"
  - "push не работает с состоянием"
  - "Нужно вызвать setTodos дважды"
  - "useState не поддерживает массивы"
answer: 0
explain: |
  Нужно создать новый массив: `setTodos([...todos, newTodo])`.
```

```quiz
id: onclick-call
type: choice
prompt: "Что не так в <button onClick={deleteItem(item.id)}>Удалить</button>?"
options:
  - "deleteItem вызывается сразу при отрисовке, а в onClick попадает его результат; нужно onClick={() => deleteItem(item.id)}"
  - "Ничего"
  - "onClick пишется с маленькой буквы"
  - "Нельзя передавать аргументы"
answer: 0
explain: |
  В фигурных скобках — выражение, которое вычисляется при отрисовке. Нужна функция, а не её вызов.
```

::::

::::part Списки, ключи и формы

### Списки и key

```tsx
<ul>
  {todos.map(todo => (
    <li key={todo.id}>{todo.title}</li>
  ))}
</ul>
```

Каждому элементу списка нужен **key** — устойчивый уникальный среди соседей идентификатор. По ключам React понимает, какой элемент добавлен, удалён или переставлен.

- Ключ — **id из данных**, а не индекс. С индексом при удалении или вставке в начало элементы «сдвигаются»: React переиспользует не те компоненты, и состояние (введённый текст, раскрытость, фокус) остаётся у чужой строки.
- Индекс допустим только для статичного списка, который не меняет порядок.
- Ключ не передаётся компоненту как prop.
- **Смена ключа пересоздаёт компонент** с чистым состоянием: `<Profile key={userId} />` — приём для сброса формы при смене пользователя.

### Согласование

При перерисовке React сравнивает деревья:

- тот же тип элемента на том же месте — компонент **сохраняется**, обновляются props;
- другой тип (`<input>` → `<textarea>`, `<A>` → `<B>`) — старое поддерево **удаляется** вместе с состоянием, создаётся новое;
- в списках элементы сопоставляются по `key`.

### Управляемые поля

Поле **управляемое**, если его значение хранится в состоянии React:

```tsx
function SignupForm() {
  const [email, setEmail] = useState("");
  return (
    <form onSubmit={e => { e.preventDefault(); register(email); }}>
      <input value={email} onChange={e => setEmail(e.target.value)} />
      <button disabled={!email.includes("@")}>Зарегистрироваться</button>
    </form>
  );
}
```

- `value` без `onChange` — поле «замерзает»: пользователь печатает, а значение не меняется.
- Состояние — источник истины: легко проверять, форматировать и сбрасывать.
- **Неуправляемое** поле хранит значение в DOM, а читают его через `ref` при отправке — проще, но меньше контроля.
- Сложные формы делают через библиотеки (React Hook Form, Formik) или через редьюсер.

### useReducer

Когда изменений состояния много и они связаны, логику выносят в **редьюсер** — чистую функцию `(state, action) => newState`:

```tsx
function reducer(state: State, action: Action): State {
  switch (action.type) {
    case "add": return { ...state, items: [...state.items, action.item] };
    case "clear": return { ...state, items: [] };
  }
}
const [state, dispatch] = useReducer(reducer, initialState);
dispatch({ type: "add", item });
```

Редьюсер легко тестировать отдельно от интерфейса, а действия описывают размеченным объединением. На том же принципе построен Redux.

:::level middle

### Почему индекс в key ломает состояние

Список из двух строк с полями ввода, ключи — индексы 0 и 1. Пользователь ввёл текст во второе поле и удалил первую строку. Теперь осталась одна строка с ключом 0 — React сопоставит её со **старой первой** строкой (ключ 0) и сохранит её состояние, а удалит компонент с ключом 1 — тот, где был введённый текст. Данные строки и её состояние разошлись. С ключом-id React удалит именно ту строку, которую удалили из данных.

```quiz
id: key-reset
type: choice
prompt: "Форма редактирования <EditProfile user={user} /> хранит черновик в своём состоянии. При выборе другого пользователя в форме остаётся черновик предыдущего. Как проще всего это исправить?"
options:
  - "<EditProfile key={user.id} user={user} />: смена ключа пересоздаёт компонент с чистым состоянием"
  - "Вызвать window.location.reload()"
  - "Сделать черновик глобальной переменной"
  - "Добавить второй useState"
answer: 0
explain: |
  Ключ задаёт идентичность компонента: новый ключ — новый экземпляр.
```

:::

```quiz
id: list-keys
type: choice
prompt: "Почему для списка задач, где можно удалять и переставлять элементы, плохо писать key={index}?"
options:
  - "При удалении или вставке индексы сдвигаются, React сопоставит не те элементы, и состояние строк (ввод, фокус) окажется у чужих задач"
  - "Индекс не может быть ключом по синтаксису"
  - "Это медленнее на порядок"
  - "Индекс не уникален"
answer: 0
explain: |
  Ключ должен быть устойчивым идентификатором из данных — обычно `id`.
variants:
  - prompt: "Что делает React с элементами списка, у которых нет key?"
    options:
      - "Предупреждает в консоли и сопоставляет элементы по порядку, как с индексом"
      - "Не отрисовывает список"
      - "Генерирует случайные ключи"
      - "Выбрасывает исключение"
    explain: |
      Без ключей при изменении списка возможны те же ошибки, что с ключом-индексом.
```

```quiz
id: controlled-input
type: choice
prompt: "Поле написано как <input value={name} /> без onChange. Что будет, когда пользователь начнёт печатать?"
options:
  - "Текст не изменится: значение задано состоянием, а обработчика, который его меняет, нет"
  - "Текст изменится, а name — нет"
  - "name обновится автоматически"
  - "Поле станет неуправляемым"
answer: 0
explain: |
  Управляемому полю нужна пара: `value` и `onChange`, который обновляет состояние.
variants:
  - prompt: "В чём преимущество управляемого поля перед неуправляемым?"
    options:
      - "Значение всегда в состоянии React: его легко проверять при вводе, форматировать, сбрасывать и показывать в других местах"
      - "Оно быстрее работает"
      - "Не нужен обработчик"
      - "Оно не перерисовывает компонент"
    explain: |
      Неуправляемое поле хранит значение в DOM, и его читают только в нужный момент через `ref`.
```

```quiz
id: derived-state
type: choice
prompt: "В компоненте есть состояние items и отдельное состояние total, которое обновляется вручную при каждом изменении items. Что лучше?"
options:
  - "Не хранить total, а вычислять при отрисовке: const total = items.reduce(...) — один источник истины"
  - "Обновлять total в двух местах для надёжности"
  - "Хранить total в localStorage"
  - "Сделать total глобальной переменной"
answer: 0
explain: |
  Производное состояние легко рассинхронизировать с исходным. Дорогое вычисление можно запомнить через `useMemo`.
```

::::

::::practice

```quiz
id: todo-render-task
type: code
lang: typescript
prompt: |
  Напишите компоненты списка задач на JSX. `TodoItem({ todo, onToggle })` возвращает `<li>` с `className` `"done"` для выполненной задачи и `""` для невыполненной; внутри — `<input>` с `type="checkbox"`, `checked={todo.done}` и `onChange`, который вызывает `onToggle(todo.id)`, а после него — текст `todo.title`. `TodoList({ todos, filter, onToggle })` — `filter` бывает `"all"`, `"active"` (невыполненные) или `"done"`; возвращает `<ul>` с `TodoItem` для подходящих задач, `key` — `todo.id`; если подходящих нет — `<p>Нет задач</p>`. React на сайте нет: тесты подставляют простую `React.createElement`, которая возвращает объекты-описания, и разворачивают компоненты.
starter: |
  interface Todo {
    id: number;
    title: string;
    done: boolean;
  }

  type Filter = "all" | "active" | "done";

  function TodoItem({ todo, onToggle }: { todo: Todo; onToggle: (id: number) => void }) {
  }

  function TodoList({ todos, filter, onToggle }: { todos: Todo[]; filter: Filter; onToggle: (id: number) => void }) {
  }
tests: |
  const React = {
    Fragment: "fragment",
    createElement: (type: any, props: any, ...children: any[]) => ({ type, props: props ?? {}, children: children.flat() }),
  };
  const render = (node: any): any => {
    if (node === null || node === undefined || node === false || node === true) return null;
    if (typeof node !== "object") return String(node);
    if (typeof node.type === "function") return render(node.type({ ...node.props, children: node.children }));
    return { type: node.type, props: node.props, children: node.children.map(render).filter((c: any) => c !== null) };
  };
  const todos = [
    { id: 7, title: "Купить чай", done: false },
    { id: 3, title: "Позвонить", done: true },
    { id: 9, title: "Написать тест", done: false },
  ];
  const toggled: number[] = [];
  const all = render(React.createElement(TodoList, { todos, filter: "all", onToggle: (id: number) => toggled.push(id) }));
  assert.equal(all.type, "ul");
  assert.equal(all.children.length, 3);
  assert.equal(React.createElement(TodoList, { todos, filter: "all", onToggle: () => {} }).type, TodoList);
  const raw = TodoList({ todos, filter: "all", onToggle: () => {} }) as any;
  assert.equal(raw.children.map((c: any) => c.props.key), [7, 3, 9]);
  const done = all.children[1];
  assert.equal([done.type, done.props.className, done.children[1]], ["li", "done", "Позвонить"]);
  assert.equal(all.children[0].props.className, "");
  const checkbox = done.children[0];
  assert.equal([checkbox.type, checkbox.props.type, checkbox.props.checked], ["input", "checkbox", true]);
  checkbox.props.onChange();
  all.children[2].children[0].props.onChange();
  assert.equal(toggled, [3, 9]);
  const active = render(React.createElement(TodoList, { todos, filter: "active", onToggle: () => {} }));
  assert.equal(active.children.map((li: any) => li.children[1]), ["Купить чай", "Написать тест"]);
  const empty = render(React.createElement(TodoList, { todos: todos.slice(0, 1), filter: "done", onToggle: () => {} }));
  assert.equal(empty, { type: "p", props: {}, children: ["Нет задач"] });
solution: |
  interface Todo {
    id: number;
    title: string;
    done: boolean;
  }

  type Filter = "all" | "active" | "done";

  function TodoItem({ todo, onToggle }: { todo: Todo; onToggle: (id: number) => void }) {
    return (
      <li className={todo.done ? "done" : ""}>
        <input type="checkbox" checked={todo.done} onChange={() => onToggle(todo.id)} />
        {todo.title}
      </li>
    );
  }

  function TodoList({ todos, filter, onToggle }: { todos: Todo[]; filter: Filter; onToggle: (id: number) => void }) {
    const visible = todos.filter(todo => (filter === "all" ? true : filter === "done" ? todo.done : !todo.done));
    if (visible.length === 0) return <p>Нет задач</p>;
    return (
      <ul>
        {visible.map(todo => (
          <TodoItem key={todo.id} todo={todo} onToggle={onToggle} />
        ))}
      </ul>
    );
  }
explain: |
  JSX превращается в вызовы `React.createElement`, и компонент возвращает обычный объект — поэтому его можно проверить без браузера. `key` берётся из данных (`todo.id`), а не из индекса: при фильтрации и удалении React сопоставит строки правильно. Отфильтрованный список вычисляется при отрисовке, а не хранится отдельным состоянием. `TodoItem` не меняет задачу сам — он сообщает родителю через `onToggle`: состояние живёт выше, данные текут вниз, события — вверх.
variants:
  - prompt: |
      Смоделируйте, как React применяет обновления состояния. `createStateCell(initial)` возвращает `get()` — значение текущей отрисовки; `set(next)` — `next` значение или функция `(prev) => новое`; обновление **не применяется сразу**, а ставится в очередь; `flush()` применяет очередь по порядку (функция получает результат предыдущего шага), очищает её и возвращает число перерисовок: `1`, если итоговое значение отличается от прежнего (`Object.is`), иначе `0`.
    starter: |
      function createStateCell<T>(initial: T) {
        return {
          get(): T {
          },
          set(next: T | ((prev: T) => T)): void {
          },
          flush(): number {
          },
        };
      }
    tests: |
      const count = createStateCell(0);
      count.set(count.get() + 1);
      count.set(count.get() + 1);
      count.set(count.get() + 1);
      assert.equal(count.get(), 0);
      assert.equal(count.flush(), 1);
      assert.equal(count.get(), 1);
      count.set(c => c + 1);
      count.set(c => c + 1);
      count.set(c => c + 1);
      assert.equal([count.flush(), count.get()], [1, 4]);
      count.set(4);
      assert.equal(count.flush(), 0);
      assert.equal(count.flush(), 0);
      const list = createStateCell<string[]>(["a"]);
      const items = list.get();
      items.push("b");
      list.set(items);
      assert.equal(list.flush(), 0);
      list.set(prev => [...prev, "c"]);
      assert.equal([list.flush(), list.get()], [1, ["a", "b", "c"]]);
    solution: |
      function createStateCell<T>(initial: T) {
        let value = initial;
        let queue: (T | ((prev: T) => T))[] = [];
        return {
          get(): T {
            return value;
          },
          set(next: T | ((prev: T) => T)): void {
            queue.push(next);
          },
          flush(): number {
            let result = value;
            for (const update of queue) {
              result = typeof update === "function" ? (update as (prev: T) => T)(result) : update;
            }
            queue = [];
            const changed = !Object.is(result, value);
            value = result;
            return changed ? 1 : 0;
          },
        };
      }
    explain: |
      Так ведёт себя `useState`: внутри обработчика `count` — снимок, поэтому три `set(count + 1)` дают +1, а функции из очереди получают результат предыдущего шага. Перерисовка одна, сколько бы обновлений ни было. Изменённый на месте массив — тот же объект, `Object.is` видит «без изменений», и перерисовки нет: поэтому состояние меняют только созданием нового значения.
```

```quiz
id: cart-reducer-task
type: code
lang: typescript
prompt: |
  Напишите редьюсер корзины для `useReducer`. Состояние: `{ items: CartItem[] }`, где `CartItem` — `{ id, name, price, qty }`. Действия: `{ type: "add", product }` — добавить товар с `qty: 1` в конец или увеличить `qty` уже лежащего; `{ type: "setQty", id, qty }` — задать количество, при `qty <= 0` товар удаляется; `{ type: "remove", id }`; `{ type: "clear" }`. Редьюсер **не меняет** старое состояние, а неизменённые товары остаются теми же объектами. Если действие ничего не меняет (удаление отсутствующего товара, `setQty` на то же значение), возвращается **то же** состояние. Также напишите `selectTotal(state)` и `selectCount(state)` — сумма и общее количество штук.
starter: |
  interface Product { id: number; name: string; price: number }
  interface CartItem extends Product { qty: number }
  interface CartState { items: CartItem[] }
  type CartAction =
    | { type: "add"; product: Product }
    | { type: "setQty"; id: number; qty: number }
    | { type: "remove"; id: number }
    | { type: "clear" };

  function cartReducer(state: CartState, action: CartAction): CartState {
  }

  function selectTotal(state: CartState): number {
  }

  function selectCount(state: CartState): number {
  }
tests: |
  const tea = { id: 1, name: "Чай", price: 300 };
  const cup = { id: 2, name: "Кружка", price: 500 };
  const empty: CartState = { items: [] };
  const s1 = cartReducer(empty, { type: "add", product: tea });
  const s2 = cartReducer(s1, { type: "add", product: cup });
  const s3 = cartReducer(s2, { type: "add", product: tea });
  assert.equal(empty.items.length, 0);
  assert.equal(s2.items[0].qty, 1);
  assert.equal(s3.items.map(i => `${i.name}x${i.qty}`), ["Чайx2", "Кружкаx1"]);
  assert.ok(s3.items[1] === s2.items[1]);
  assert.equal([selectTotal(s3), selectCount(s3)], [1100, 3]);
  const s4 = cartReducer(s3, { type: "setQty", id: 2, qty: 3 });
  assert.equal(selectTotal(s4), 2100);
  assert.ok(cartReducer(s4, { type: "setQty", id: 2, qty: 3 }) === s4);
  assert.ok(cartReducer(s4, { type: "remove", id: 99 }) === s4);
  const s5 = cartReducer(s4, { type: "setQty", id: 1, qty: 0 });
  assert.equal(s5.items.map(i => i.id), [2]);
  assert.equal(cartReducer(s5, { type: "remove", id: 2 }), { items: [] });
  assert.equal(cartReducer(s4, { type: "clear" }), { items: [] });
  assert.equal(s4.items.length, 2);
solution: |
  interface Product { id: number; name: string; price: number }
  interface CartItem extends Product { qty: number }
  interface CartState { items: CartItem[] }
  type CartAction =
    | { type: "add"; product: Product }
    | { type: "setQty"; id: number; qty: number }
    | { type: "remove"; id: number }
    | { type: "clear" };

  function cartReducer(state: CartState, action: CartAction): CartState {
    switch (action.type) {
      case "add": {
        const existing = state.items.find(item => item.id === action.product.id);
        if (!existing) return { items: [...state.items, { ...action.product, qty: 1 }] };
        return { items: state.items.map(item => (item === existing ? { ...item, qty: item.qty + 1 } : item)) };
      }
      case "setQty": {
        const existing = state.items.find(item => item.id === action.id);
        if (!existing || existing.qty === action.qty) return state;
        if (action.qty <= 0) return { items: state.items.filter(item => item !== existing) };
        return { items: state.items.map(item => (item === existing ? { ...item, qty: action.qty } : item)) };
      }
      case "remove":
        return state.items.some(item => item.id === action.id)
          ? { items: state.items.filter(item => item.id !== action.id) }
          : state;
      case "clear":
        return state.items.length === 0 ? state : { items: [] };
    }
  }

  function selectTotal(state: CartState): number {
    return state.items.reduce((sum, item) => sum + item.price * item.qty, 0);
  }

  function selectCount(state: CartState): number {
    return state.items.reduce((sum, item) => sum + item.qty, 0);
  }
explain: |
  Редьюсер — чистая функция: новое состояние строится из старого без изменений на месте, поэтому старые версии остаются целыми, а React видит изменение по новой ссылке. Неизменённые товары переиспользуются — компоненты строк с `React.memo` не перерисуются. Возврат того же объекта, когда ничего не изменилось, позволяет React пропустить перерисовку. Сумма и количество — производные данные: их вычисляют селекторы, а не хранят в состоянии.
variants:
  - prompt: |
      Напишите редьюсер формы регистрации. Состояние: `{ values, touched, submitted }`, где `values` и `touched` — объекты по полям `name`, `email`, `password`, `confirm`. Действия: `{ type: "change", field, value }`, `{ type: "blur", field }` (поле тронуто), `{ type: "submit" }` (отмечает `submitted: true`), `{ type: "reset" }` (начальное состояние). Редьюсер не меняет старое состояние. `validate(values)` возвращает объект ошибок только для неверных полей: `name` — `"Введите имя"`, если после обрезки пробелов пусто; `email` — `"Неверный email"` без `@`; `password` — `"Минимум 8 символов"`; `confirm` — `"Пароли не совпадают"`. `visibleErrors(state)` — ошибки только тронутых полей, а после отправки — все.
    starter: |
      type Field = "name" | "email" | "password" | "confirm";
      interface FormState {
        values: Record<Field, string>;
        touched: Record<Field, boolean>;
        submitted: boolean;
      }
      type FormAction =
        | { type: "change"; field: Field; value: string }
        | { type: "blur"; field: Field }
        | { type: "submit" }
        | { type: "reset" };

      const initialForm: FormState = {
        values: { name: "", email: "", password: "", confirm: "" },
        touched: { name: false, email: false, password: false, confirm: false },
        submitted: false,
      };

      function formReducer(state: FormState, action: FormAction): FormState {
      }

      function validate(values: Record<Field, string>): Partial<Record<Field, string>> {
      }

      function visibleErrors(state: FormState): Partial<Record<Field, string>> {
      }
    tests: |
      let state = formReducer(initialForm, { type: "change", field: "name", value: "  " });
      assert.equal(initialForm.values.name, "");
      state = formReducer(state, { type: "blur", field: "name" });
      state = formReducer(state, { type: "change", field: "email", value: "anna" });
      assert.equal(visibleErrors(state), { name: "Введите имя" });
      state = formReducer(state, { type: "submit" });
      assert.equal(visibleErrors(state), {
        name: "Введите имя",
        email: "Неверный email",
        password: "Минимум 8 символов",
      });
      state = formReducer(state, { type: "change", field: "password", value: "12345678" });
      state = formReducer(state, { type: "change", field: "confirm", value: "1234567" });
      assert.equal(validate(state.values).confirm, "Пароли не совпадают");
      const filled = { name: "Аня", email: "a@a.ru", password: "12345678", confirm: "12345678" };
      assert.equal(validate(filled), {});
      assert.equal(formReducer(state, { type: "reset" }), initialForm);
      assert.equal(initialForm.touched.name, false);
    solution: |
      type Field = "name" | "email" | "password" | "confirm";
      interface FormState {
        values: Record<Field, string>;
        touched: Record<Field, boolean>;
        submitted: boolean;
      }
      type FormAction =
        | { type: "change"; field: Field; value: string }
        | { type: "blur"; field: Field }
        | { type: "submit" }
        | { type: "reset" };

      const initialForm: FormState = {
        values: { name: "", email: "", password: "", confirm: "" },
        touched: { name: false, email: false, password: false, confirm: false },
        submitted: false,
      };

      function formReducer(state: FormState, action: FormAction): FormState {
        switch (action.type) {
          case "change":
            return { ...state, values: { ...state.values, [action.field]: action.value } };
          case "blur":
            return { ...state, touched: { ...state.touched, [action.field]: true } };
          case "submit":
            return { ...state, submitted: true };
          case "reset":
            return initialForm;
        }
      }

      function validate(values: Record<Field, string>): Partial<Record<Field, string>> {
        const errors: Partial<Record<Field, string>> = {};
        if (values.name.trim() === "") errors.name = "Введите имя";
        if (!values.email.includes("@")) errors.email = "Неверный email";
        if (values.password.length < 8) errors.password = "Минимум 8 символов";
        if (values.confirm !== values.password) errors.confirm = "Пароли не совпадают";
        return errors;
      }

      function visibleErrors(state: FormState): Partial<Record<Field, string>> {
        const errors = validate(state.values);
        if (state.submitted) return errors;
        const visible: Partial<Record<Field, string>> = {};
        for (const field of Object.keys(errors) as Field[]) {
          if (state.touched[field]) visible[field] = errors[field];
        }
        return visible;
      }
    explain: |
      Ошибки не хранятся в состоянии — они вычисляются из значений, поэтому не могут разойтись с ними. «Тронутые» поля нужны, чтобы не ругать пользователя, пока он не дошёл до поля; после попытки отправки показываются все ошибки. Вычисляемый ключ `[action.field]` обновляет одно поле, создавая новый объект. Библиотеки форм устроены по тому же принципу.
```

::::

::::traps

- **JSX — вызов функции**, а не HTML; `className`, `htmlFor`, `style` объектом.
- **`{count && ...}` при 0 рисует «0».**
- **Состояние — снимок отрисовки**; зависящее от прошлого — `set(prev => ...)`.
- **Менять состояние на месте нельзя** — новый объект или массив.
- **`onClick={f()}` вызывает функцию при отрисовке.**
- **key — устойчивый id, не индекс**; смена key пересоздаёт компонент.
- **Производные данные вычислять**, а не хранить отдельно.
- **`value` без `onChange` замораживает поле.**

::::

::::summary

```quiz
id: react-components-recall
type: recall
prompt: Что нужно знать о компонентах и состоянии в React?
answer: |
  **Идея:** интерфейс — функция от состояния; React вызывает компоненты, сравнивает описания (согласование, виртуальный DOM) и меняет в DOM только отличия.
  **JSX:** компилируется в createElement и возвращает объект; выражения в {}, className, htmlFor, style объектом, фрагменты, компоненты с большой буквы; строки экранируются (dangerouslySetInnerHTML — явная вставка HTML); условная отрисовка и ловушка с 0.
  **Компоненты:** функции от props; props только для чтения, данные сверху вниз; children; чистота при отрисовке.
  **Состояние:** useState и сеттер планирует перерисовку; состояние — снимок; группировка обновлений; функциональные обновления; неизменяемость (новые объекты и массивы); события — функции, не вызовы; подъём состояния в общего родителя, один источник истины, производные данные вычислять.
  **Списки и формы:** key из данных, не индекс; смена key пересоздаёт компонент; согласование по типу элемента; управляемые поля (value + onChange) и неуправляемые (ref); useReducer — чистая функция (state, action) => state.
  **Middle:** почему индекс в key переносит состояние на чужую строку.
```

::::

::::test

```quiz
id: test-declarative
type: choice
part: "JSX и компоненты"
prompt: "Что значит, что React декларативный?"
options:
  - "Вы описываете, как интерфейс должен выглядеть при текущих данных, а React сам вычисляет, какие изменения внести в DOM"
  - "React пишет код за программиста"
  - "Компоненты объявляются в HTML"
  - "React не использует JavaScript"
answer: 0
explain: |
  В императивном подходе вы сами находите узлы DOM и меняете их по шагам.
```

```quiz
id: test-props-readonly
type: choice
part: "JSX и компоненты"
prompt: "Компонент получил props.items и хочет отсортировать их для показа. Как правильно?"
options:
  - "const sorted = [...props.items].sort(...) — копия: props менять нельзя"
  - "props.items.sort(...)"
  - "props.items = props.items.sort(...)"
  - "Сохранить props в глобальную переменную"
answer: 0
explain: |
  `sort` меняет массив на месте, а props принадлежат родителю.
```

```quiz
id: test-fragment
type: choice
part: "JSX и компоненты"
prompt: "Компонент должен вернуть <dt> и <dd> без обёртки, чтобы не сломать разметку <dl>. Как?"
options:
  - "Обернуть их во фрагмент <>...</>: он не создаёт элемент в DOM"
  - "Обернуть в <div>"
  - "Вернуть массив строк"
  - "Это невозможно"
answer: 0
explain: |
  Фрагмент группирует элементы без лишнего узла. Если нужен `key`, пишут `<Fragment key={...}>`.
```

```quiz
id: test-children
type: choice
part: "JSX и компоненты"
prompt: "Что попадёт в props.children компонента в <Card><h2>Заголовок</h2></Card>?"
options:
  - "Элемент <h2>Заголовок</h2>"
  - "Строка \"Card\""
  - "undefined"
  - "Массив всех компонентов страницы"
answer: 0
explain: |
  `children` — содержимое между открывающим и закрывающим тегом. Так делают обёртки: модальные окна, карточки, раскладки.
```

```quiz
id: test-snapshot
type: choice
part: "Состояние и события"
prompt: "В обработчике: setName(\"Боб\"); console.log(name); — name было \"Аня\". Что выведет консоль?"
options:
  - "\"Аня\": сеттер планирует перерисовку, а переменная текущей отрисовки не меняется"
  - "\"Боб\""
  - "undefined"
  - "Ошибку"
answer: 0
explain: |
  Новое значение будет в `name` только при следующем вызове компонента.
```

```quiz
id: test-object-state
type: choice
part: "Состояние и события"
prompt: "Состояние user = { name: \"Аня\", age: 25 }. Как правильно изменить только возраст?"
options:
  - "setUser({ ...user, age: 26 })"
  - "user.age = 26"
  - "setUser({ age: 26 })"
  - "user.age = 26; setUser(user)"
answer: 0
explain: |
  `setUser({ age: 26 })` потеряет `name`: сеттер `useState` заменяет значение целиком, а не сливает.
```

```quiz
id: test-lift-state
type: choice
part: "Состояние и события"
prompt: "Два соседних компонента должны показывать и менять одно и то же значение фильтра. Где хранить состояние?"
options:
  - "В ближайшем общем родителе: передавать значение и функцию изменения через props"
  - "В каждом компоненте отдельно и синхронизировать"
  - "В глобальной переменной"
  - "В DOM-атрибуте"
answer: 0
explain: |
  Это подъём состояния. Если общий родитель далеко, используют контекст или библиотеку состояния.
```

```quiz
id: test-batching
type: choice
part: "Состояние и события"
prompt: "В одном обработчике вызваны setA(1) и setB(2). Сколько раз перерисуется компонент?"
options:
  - "Один: React группирует обновления в обработчике"
  - "Два"
  - "Ни одного"
  - "Зависит от порядка вызовов"
answer: 0
explain: |
  С React 18 обновления группируются везде, в том числе в промисах и таймерах.
```

```quiz
id: test-key-unique
type: choice
part: "Списки, ключи и формы"
prompt: "Какое значение лучше всего подходит для key у строк таблицы заказов?"
options:
  - "order.id"
  - "Math.random()"
  - "Индекс в массиве"
  - "order.status"
answer: 0
explain: |
  Случайный ключ меняется при каждой отрисовке — React будет пересоздавать все строки. Статус не уникален.
```

```quiz
id: test-type-change
type: choice
part: "Списки, ключи и формы"
prompt: "При переключении режима компонент рендерит <textarea> вместо <input> на том же месте. Что будет с введённым текстом?"
options:
  - "Пропадёт, если он хранится в DOM: другой тип элемента — React удаляет старый узел и создаёт новый"
  - "Сохранится"
  - "Перенесётся автоматически"
  - "React выбросит ошибку"
answer: 0
explain: |
  Если текст хранится в состоянии родителя (управляемое поле), он сохранится и подставится в новое поле.
```

```quiz
id: test-reducer-pure
type: choice
part: "Списки, ключи и формы"
prompt: "Что из этого нельзя делать в редьюсере для useReducer?"
options:
  - "Отправлять запрос на сервер и менять переданное состояние"
  - "Возвращать новый объект"
  - "Использовать switch по action.type"
  - "Возвращать то же состояние, если ничего не изменилось"
answer: 0
explain: |
  Редьюсер должен быть чистой функцией. Побочные эффекты выполняют в обработчиках событий или эффектах.
```

```quiz
id: test-uncontrolled
type: choice
part: "Списки, ключи и формы"
prompt: "Что такое неуправляемое поле ввода?"
options:
  - "Поле, значение которого хранит DOM; React читает его через ref, например при отправке формы"
  - "Поле без атрибута name"
  - "Поле, которое нельзя редактировать"
  - "Поле вне формы"
answer: 0
explain: |
  Неуправляемые поля проще, но проверять ввод на лету с ними неудобно.
```

```quiz
id: test-index-key-bug
type: choice
part: "Списки, ключи и формы"
level: middle
prompt: "Список строк с полями ввода, key — индекс. Пользователь ввёл текст во вторую строку и удалил первую. Что увидит?"
options:
  - "Введённый текст пропадёт или окажется не у той строки: React удалил компонент с последним ключом, а не тот, что удалили из данных"
  - "Всё сработает правильно"
  - "Список не обновится"
  - "React выбросит ошибку о ключах"
answer: 0
explain: |
  Ключи-индексы сдвигаются при удалении, и состояние компонентов расходится с данными.
```

```quiz
id: test-key-remount
type: choice
part: "Списки, ключи и формы"
level: middle
prompt: "Что произойдёт с компонентом, если при следующей отрисовке у него изменится key?"
options:
  - "React удалит старый экземпляр и создаст новый с начальным состоянием"
  - "Обновятся только props"
  - "Ничего"
  - "Компонент исчезнет со страницы"
answer: 0
explain: |
  Этим пользуются, чтобы сбросить состояние формы при смене редактируемой записи.
```

::::
