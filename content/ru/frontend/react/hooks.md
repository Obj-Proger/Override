---
id: fe.react.hooks
title: Хуки, эффекты и мемоизация
level: junior
tracks: [frontend, fullstack]
minutes: 50
order: 2
requires: [fe.react.components]
quickCheck: [effect-deps, stale-closure, rules-of-hooks, memo-inline]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-fetch-render
type: choice
prompt: "Компонент вызывает fetch(\"/api/user\") прямо в теле функции, а результат кладёт в состояние через setUser. Что произойдёт?"
options:
  - "Бесконечный цикл: setUser вызывает перерисовку, перерисовка снова вызывает fetch, и так далее"
  - "Запрос выполнится один раз"
  - "React запретит fetch"
  - "Ничего не отобразится"
answer: 0
explain: |
  Тело компонента должно быть чистым и выполняется при каждой отрисовке. Побочные действия вроде запросов выносят в эффекты или обработчики событий.
```

::::

::::part useEffect и жизненный цикл

### Что такое эффект

Отрисовка должна быть чистой. Но иногда компоненту нужно синхронизироваться с чем-то **вне React**: подписаться на событие окна, запустить таймер, загрузить данные, подключиться к WebSocket. Для этого есть `useEffect`:

```tsx
useEffect(() => {
  const onResize = () => setWidth(window.innerWidth);
  window.addEventListener("resize", onResize);
  return () => window.removeEventListener("resize", onResize);  // очистка
}, []);
```

- функция эффекта выполняется **после** отрисовки и обновления DOM;
- возвращённая функция — **очистка**: React вызывает её перед следующим запуском эффекта и при удалении компонента.

### Массив зависимостей

| Запись | Когда выполняется эффект |
|---|---|
| `useEffect(fn)` | после **каждой** отрисовки |
| `useEffect(fn, [])` | один раз после первой отрисовки (монтирования) |
| `useEffect(fn, [a, b])` | после первой отрисовки и когда изменилось `a` или `b` (`Object.is`) |

В зависимости перечисляют **все** значения из компонента, которые использует эффект: props, состояние, функции. Линтер `react-hooks/exhaustive-deps` подсказывает пропущенные. Пропустить зависимость — значит получить эффект, работающий со старыми данными.

### Жизненный цикл через эффекты

```tsx
useEffect(() => {
  const connection = connect(roomId);  // подключиться
  return () => connection.close();     // отключиться
}, [roomId]);
```

Смена `roomId`: очистка со старым `roomId` → эффект с новым. Удаление компонента: последняя очистка. Так одна пара «подписка/отписка» заменяет методы жизненного цикла классовых компонентов (`componentDidMount`, `componentDidUpdate`, `componentWillUnmount`).

### StrictMode

В режиме разработки внутри `<StrictMode>` React **монтирует компонент дважды**: эффект → очистка → эффект. Так проверяется, что очистка написана правильно. Если из-за этого что-то ломается (двойная подписка, двойной запрос без отмены), — ошибка в очистке, а не в React. В продакшен-сборке повтора нет.

### Устаревшее замыкание

```tsx
function Timer() {
  const [seconds, setSeconds] = useState(0);
  useEffect(() => {
    const id = setInterval(() => setSeconds(seconds + 1), 1000);  // seconds всегда 0
    return () => clearInterval(id);
  }, []);
  return <p>{seconds}</p>;
}
```

Эффект запустился один раз и «запомнил» `seconds` из первой отрисовки — это **устаревшее замыкание**. Таймер будет ставить 1 снова и снова. Исправления: функциональное обновление `setSeconds(s => s + 1)` или честный список зависимостей.

### Когда эффект не нужен

- Вычислить данные из props и состояния — прямо при отрисовке, без эффекта и лишнего состояния.
- Реагировать на действие пользователя (отправить форму, показать уведомление) — в **обработчике события**.
- Эффект нужен для синхронизации с внешней системой, а не для «сделать что-то после изменения состояния».

```quiz
id: effect-deps
type: choice
prompt: "Когда выполнится эффект useEffect(() => { document.title = `Корзина (${count})`; }, [count])?"
options:
  - "После первой отрисовки и после каждой отрисовки, в которой изменилось count"
  - "Только один раз"
  - "Перед каждой отрисовкой"
  - "После каждой отрисовки, независимо от count"
answer: 0
explain: |
  Пустой массив — один раз, без массива — каждый раз, с зависимостями — когда изменилась хотя бы одна.
variants:
  - prompt: "Эффект подписывается на событие окна: useEffect(() => { window.addEventListener(\"resize\", onResize); }, []). Чего не хватает?"
    options:
      - "Очистки: return () => window.removeEventListener(\"resize\", onResize), иначе после удаления компонента обработчик останется и будет утечка"
      - "Ничего"
      - "Зависимости window в массиве"
      - "Вызова onResize в эффекте"
    explain: |
      Всё, что эффект подписал или запустил, его очистка должна отписать или остановить.
```

```quiz
id: stale-closure
type: choice
prompt: "В эффекте с пустыми зависимостями: setInterval(() => setSeconds(seconds + 1), 1000). Что будет на экране?"
options:
  - "1, и дальше не растёт: колбэк навсегда видит seconds = 0 из первой отрисовки"
  - "1, 2, 3, ..."
  - "0"
  - "Ошибка"
answer: 0
explain: |
  Это устаревшее замыкание. Функциональное обновление `setSeconds(s => s + 1)` не зависит от захваченного значения.
variants:
  - prompt: "Как исправить таймер setInterval(() => setSeconds(seconds + 1), 1000) в эффекте с пустыми зависимостями, не пересоздавая интервал?"
    options:
      - "setInterval(() => setSeconds(s => s + 1), 1000): функция получает актуальное значение"
      - "Убрать массив зависимостей"
      - "Сделать seconds глобальной переменной"
      - "Вызывать setSeconds дважды"
    explain: |
      Без массива зависимостей интервал пересоздавался бы при каждой отрисовке — работать будет, но это расточительно.
```

```quiz
id: strict-double
type: choice
prompt: "В режиме разработки эффект с подпиской выполнился дважды подряд. Почему?"
options:
  - "StrictMode нарочно монтирует компонент дважды (эффект, очистка, эффект), чтобы проверить очистку; в продакшене этого нет"
  - "Это ошибка React"
  - "Эффекты всегда выполняются дважды"
  - "Компонент отрисован в двух местах"
answer: 0
explain: |
  Если повторный запуск что-то ломает, значит, очистка эффекта неполная.
```

::::

::::part useRef и мемоизация

### useRef

`useRef(начальное)` возвращает объект `{ current }`, который **живёт между отрисовками**. Изменение `ref.current` **не вызывает** перерисовку.

Два применения:

```tsx
// 1. Доступ к DOM-элементу
const inputRef = useRef<HTMLInputElement>(null);
<input ref={inputRef} />
inputRef.current?.focus();

// 2. Изменяемое значение, которое не нужно показывать
const timerId = useRef<number | null>(null);
timerId.current = window.setTimeout(save, 500);
```

Сравнение: состояние — для того, что видно на экране; ref — для служебных значений (id таймера, предыдущее значение, флаг «уже отправлено»). Читать и менять `ref.current` во время отрисовки не стоит — только в эффектах и обработчиках.

### Когда компонент перерисовывается

Компонент перерисовывается, когда изменилось его состояние, изменился контекст, который он читает, или **перерисовался родитель** — даже если props те же. Обычно это быстро: React сравнит результат и не тронет DOM. Оптимизировать имеет смысл, только когда перерисовка заметно тормозит.

### React.memo, useMemo, useCallback

- `React.memo(Component)` — пропускает перерисовку, если props **поверхностно** равны прошлым (каждое свойство сравнивается через `Object.is`).
- `useMemo(() => вычисление, [deps])` — запоминает **результат** дорогого вычисления до изменения зависимостей.
- `useCallback(fn, [deps])` — запоминает **функцию**, чтобы её ссылка не менялась между отрисовками.

Ловушка: объект или стрелка, созданные прямо в JSX, — **новые при каждой отрисовке**, и `React.memo` бесполезен:

```tsx
const Row = React.memo(function Row({ item, onSelect, style }: RowProps) { ... });

<Row item={item} style={{ color: "red" }} onSelect={() => select(item.id)} />  // новые props каждый раз

const style = useMemo(() => ({ color: "red" }), []);
const handleSelect = useCallback((id: number) => select(id), [select]);
<Row item={item} style={style} onSelect={handleSelect} />  // ссылки стабильны
```

`useCallback` сам по себе ничего не ускоряет — он полезен, когда функцию получает мемоизированный компонент или она стоит в зависимостях эффекта.

### Правила хуков

1. Вызывать хуки **только на верхнем уровне** компонента: не в условиях, циклах и вложенных функциях.
2. Вызывать хуки **только из компонентов и своих хуков**.

Причина: React хранит состояние хуков **по порядку вызова**. Первый `useState` — первая ячейка, второй — вторая. Если хук вызван в условии, при другой отрисовке порядок сдвинется, и состояния перепутаются.

```quiz
id: rules-of-hooks
type: choice
prompt: "Почему нельзя писать if (isLoggedIn) { const [name, setName] = useState(\"\"); }?"
options:
  - "React сопоставляет хуки по порядку вызова; хук в условии сдвинет порядок при другой отрисовке, и состояния перепутаются"
  - "useState нельзя вызывать с пустой строкой"
  - "Внутри if нельзя объявлять переменные"
  - "Это допустимо"
answer: 0
explain: |
  Хуки вызываются в одном и том же порядке при каждой отрисовке. Условие ставят внутрь хука или в JSX, а не вокруг вызова.
variants:
  - prompt: "Как React понимает, какое значение вернуть каждому из трёх вызовов useState в компоненте?"
    options:
      - "По порядку вызова: первый useState получает первую ячейку состояния, второй — вторую"
      - "По имени переменной"
      - "По начальному значению"
      - "По номеру строки в файле"
    explain: |
      Имена переменных React не видит — поэтому порядок вызова хуков должен быть одинаковым при каждой отрисовке.
```

```quiz
id: memo-inline
type: choice
prompt: "Компонент Row обёрнут в React.memo, а родитель передаёт <Row item={item} onSelect={() => select(item.id)} />. Помогает ли memo?"
options:
  - "Нет: стрелочная функция новая при каждой отрисовке родителя, props поверхностно не равны"
  - "Да, memo сравнивает функции по содержимому"
  - "Да, memo пропускает все перерисовки"
  - "Нет, memo работает только с классами"
answer: 0
explain: |
  Нужна стабильная ссылка: `useCallback` в родителе и передача `id` при вызове внутри `Row`.
variants:
  - prompt: "Компонент Chart обёрнут в React.memo и получает options={{ animate: true }}. Почему Chart перерисовывается при каждой отрисовке родителя?"
    options:
      - "Литерал объекта создаёт новый объект каждый раз; поверхностное сравнение видит другую ссылку"
      - "memo не работает с объектами"
      - "Chart слишком большой"
      - "options — зарезервированное имя"
    explain: |
      Объект выносят в константу вне компонента или запоминают через `useMemo`.
```

```quiz
id: ref-vs-state
type: choice
prompt: "Нужно хранить id таймера, чтобы отменить его при следующем вводе. Значение не показывается на экране. Что использовать?"
options:
  - "useRef: значение живёт между отрисовками, а его изменение не вызывает перерисовку"
  - "useState"
  - "Обычную переменную в теле компонента"
  - "useMemo"
answer: 0
explain: |
  Обычная переменная обнулится при следующей отрисовке, а состояние вызовет лишнюю перерисовку.
```

::::

::::part Свои хуки и данные

### Свои хуки

Повторяющуюся логику с хуками выносят в **свой хук** — функцию, имя которой начинается с `use`:

```tsx
function useLocalStorage<T>(key: string, initial: T) {
  const [value, setValue] = useState<T>(() => {
    const saved = localStorage.getItem(key);
    return saved !== null ? (JSON.parse(saved) as T) : initial;
  });
  useEffect(() => {
    localStorage.setItem(key, JSON.stringify(value));
  }, [key, value]);
  return [value, setValue] as const;
}

const [theme, setTheme] = useLocalStorage("theme", "light");
```

- Свой хук делит **логику**, а не состояние: каждый компонент, который его вызывает, получает собственное состояние.
- Функция в `useState(() => ...)` — **ленивая инициализация**: дорогое начальное значение вычисляется один раз, а не при каждой отрисовке.

### Загрузка данных

```tsx
function useUser(id: number) {
  const [state, setState] = useState<{ user?: User; error?: string; loading: boolean }>({ loading: true });
  useEffect(() => {
    let ignore = false;
    setState({ loading: true });
    fetch(`/api/users/${id}`)
      .then(r => (r.ok ? r.json() : Promise.reject(new Error(`HTTP ${r.status}`))))
      .then(user => { if (!ignore) setState({ user, loading: false }); })
      .catch(e => { if (!ignore) setState({ error: e.message, loading: false }); });
    return () => { ignore = true; };  // ответ для старого id будет проигнорирован
  }, [id]);
  return state;
}
```

Флаг `ignore` в очистке защищает от **гонки**: если `id` сменился, пока шёл запрос, старый ответ не перезапишет новый. Вместо флага можно отменять запрос через `AbortController`.

На практике загрузку данных отдают библиотекам: **TanStack Query** (React Query), SWR. Они кэшируют ответы, повторяют запросы при ошибках, отменяют устаревшие и обновляют данные при возврате на вкладку.

### Контекст

Передавать данные через много уровней props (**prop drilling**) неудобно. **Контекст** делает значение доступным всему поддереву:

```tsx
const ThemeContext = createContext<"light" | "dark">("light");

<ThemeContext.Provider value={theme}>
  <App />
</ThemeContext.Provider>

const theme = useContext(ThemeContext);  // в любом вложенном компоненте
```

Когда значение провайдера меняется, перерисовываются **все** компоненты, которые его читают. Контекст подходит для редко меняющихся данных: тема, текущий пользователь, язык. Для часто меняющегося общего состояния берут библиотеки (Redux Toolkit, Zustand) или разбивают контекст.

:::level middle

### useLayoutEffect

`useLayoutEffect` выполняется **синхронно после изменения DOM, но до отрисовки браузером**. Нужен, когда эффект измеряет элемент и сразу меняет раскладку (позиция подсказки), чтобы пользователь не увидел мигание. Он блокирует отрисовку, поэтому по умолчанию — `useEffect`.

### Почему хуки устроены как массив

Внутри React у каждого экземпляра компонента есть список ячеек. Во время отрисовки указатель идёт по нему: каждый вызов хука берёт следующую ячейку. `useState` хранит в ячейке значение, `useRef` — объект, `useEffect` — функцию, зависимости и очистку. После отрисовки React сравнивает новые зависимости эффектов со старыми и запускает только изменившиеся. Поэтому порядок вызовов — часть контракта.

```quiz
id: custom-hook-state
type: choice
prompt: "Два компонента вызывают один и тот же свой хук useCounter(), внутри которого useState(0). Общий ли у них счётчик?"
options:
  - "Нет: у каждого вызова своё состояние; свой хук делит логику, а не данные"
  - "Да, хук хранит одно состояние на всё приложение"
  - "Да, если хук объявлен в одном файле"
  - "Зависит от имени хука"
answer: 0
explain: |
  Общее состояние поднимают в родителя, контекст или внешнее хранилище.
```

:::

```quiz
id: fetch-race
type: choice
prompt: "Эффект загружает профиль по userId с зависимостью [userId]. Пользователь быстро переключил профиль, и ответ на старый запрос пришёл последним. Как не показать чужие данные?"
options:
  - "В очистке эффекта ставить флаг ignore = true (или вызывать abort()), а в обработчике ответа проверять его"
  - "Убрать зависимость userId"
  - "Добавить второй useEffect"
  - "Использовать useMemo"
answer: 0
explain: |
  Очистка выполняется перед повторным запуском эффекта, поэтому ответ для старого `userId` будет проигнорирован.
```

```quiz
id: context-rerender
type: choice
prompt: "В контекст положили объект со всеми данными приложения, который меняется при каждом нажатии клавиши в поиске. Какая проблема?"
options:
  - "При каждом изменении значения перерисовываются все компоненты, читающие этот контекст"
  - "Контекст не может хранить объекты"
  - "Значение контекста нельзя менять"
  - "Проблемы нет"
answer: 0
explain: |
  Контекст хорош для редко меняющихся данных. Часто меняющееся состояние держат ближе к месту использования или в библиотеке с подпиской на часть состояния.
```

```quiz
id: lazy-init
type: choice
prompt: "Чем useState(() => loadDraft()) лучше useState(loadDraft())?"
options:
  - "Функция вызывается только при первой отрисовке; во втором варианте loadDraft() выполняется при каждой отрисовке, а результат отбрасывается"
  - "Ничем"
  - "Второй вариант не скомпилируется"
  - "Первый вариант вызывает loadDraft при каждом изменении"
answer: 0
explain: |
  Это ленивая инициализация: полезна, когда начальное значение дорого вычислять (разбор JSON из localStorage).
```

::::

::::practice

```quiz
id: hooks-runtime-task
type: code
lang: typescript
prompt: |
  Напишите маленькую среду выполнения хуков, чтобы понять, как они устроены. `createRoot(component)` — `component` получает объект `{ useState, useEffect, useRef }` и возвращает результат отрисовки. `render()` вызывает компонент и возвращает результат; хуки хранятся в ячейках **по порядку вызова**. `useState(initial)` возвращает `[value, set]`, `set` принимает значение или функцию от предыдущего и сразу меняет ячейку (новую отрисовку вызывают тесты). `useRef(initial)` возвращает один и тот же объект `{ current }`. `useEffect(effect, deps?)` — после отрисовки, в порядке объявления: если `deps` нет, или это первая отрисовка, или хоть одна зависимость изменилась (`Object.is`), сначала вызвать прошлую очистку (если была), потом эффект и сохранить его очистку. `unmount()` вызывает все сохранённые очистки по порядку. Если число вызовов хуков изменилось между отрисовками — бросить `Error("Хуки вызваны в другом порядке")`.
starter: |
  type Setter<T> = (next: T | ((prev: T) => T)) => void;
  type Effect = () => void | (() => void);

  interface Hooks {
    useState<T>(initial: T): [T, Setter<T>];
    useEffect(effect: Effect, deps?: unknown[]): void;
    useRef<T>(initial: T): { current: T };
  }

  function createRoot<R>(component: (hooks: Hooks) => R) {
    return {
      render(): R {
      },
      unmount(): void {
      },
    };
  }
tests: |
  const log: string[] = [];
  let setCount: any;
  const root = createRoot(({ useState, useEffect, useRef }) => {
    const [count, set] = useState(0);
    setCount = set;
    const renders = useRef(0);
    renders.current++;
    useEffect(() => {
      log.push("mount");
      return () => log.push("unmount");
    }, []);
    useEffect(() => {
      log.push(`count ${count}`);
      return () => log.push(`cleanup ${count}`);
    }, [count]);
    useEffect(() => {
      log.push("every");
    });
    return `${count}/${renders.current}`;
  });
  assert.equal(root.render(), "0/1");
  setCount(1);
  assert.equal(root.render(), "1/2");
  setCount((c: number) => c + 1);
  setCount((c: number) => c + 1);
  assert.equal(root.render(), "3/3");
  assert.equal(root.render(), "3/4");
  root.unmount();
  assert.equal(log, [
    "mount", "count 0", "every",
    "cleanup 0", "count 1", "every",
    "cleanup 1", "count 3", "every",
    "every",
    "unmount", "cleanup 3",
  ]);

  let withExtra = true;
  const broken = createRoot(({ useState }) => {
    if (withExtra) useState("лишний");
    const [value] = useState(1);
    return value;
  });
  broken.render();
  withExtra = false;
  assert.throws(() => broken.render(), "Хуки вызваны в другом порядке");
solution: |
  type Setter<T> = (next: T | ((prev: T) => T)) => void;
  type Effect = () => void | (() => void);

  interface Hooks {
    useState<T>(initial: T): [T, Setter<T>];
    useEffect(effect: Effect, deps?: unknown[]): void;
    useRef<T>(initial: T): { current: T };
  }

  type EffectSlot = { deps?: unknown[]; cleanup?: () => void };

  function createRoot<R>(component: (hooks: Hooks) => R) {
    const slots: unknown[] = [];
    let index = 0;
    let rendered = false;
    let pending: { slot: EffectSlot; effect: Effect }[] = [];

    const hooks: Hooks = {
      useState<T>(initial: T): [T, Setter<T>] {
        const i = index++;
        if (!rendered) slots[i] = { value: initial };
        const slot = slots[i] as { value: T };
        const set: Setter<T> = next => {
          slot.value = typeof next === "function" ? (next as (prev: T) => T)(slot.value) : next;
        };
        return [slot.value, set];
      },
      useRef<T>(initial: T): { current: T } {
        const i = index++;
        if (!rendered) slots[i] = { current: initial };
        return slots[i] as { current: T };
      },
      useEffect(effect: Effect, deps?: unknown[]): void {
        const i = index++;
        if (!rendered) slots[i] = {};
        const slot = slots[i] as EffectSlot;
        const changed = !rendered || deps === undefined || slot.deps === undefined
          || deps.length !== slot.deps.length || deps.some((dep, k) => !Object.is(dep, slot.deps![k]));
        if (changed) pending.push({ slot, effect });
        slot.deps = deps;
      },
    };

    return {
      render(): R {
        index = 0;
        pending = [];
        const result = component(hooks);
        if (rendered && index !== slots.length) throw new Error("Хуки вызваны в другом порядке");
        rendered = true;
        for (const { slot, effect } of pending) {
          slot.cleanup?.();
          const cleanup = effect();
          slot.cleanup = typeof cleanup === "function" ? cleanup : undefined;
        }
        return result;
      },
      unmount(): void {
        for (const slot of slots) {
          const effectSlot = slot as EffectSlot;
          if (typeof effectSlot.cleanup === "function") effectSlot.cleanup();
        }
      },
    };
  }
explain: |
  Хуки — это массив ячеек и указатель, который при каждой отрисовке начинает с нуля: поэтому React не знает имён переменных и требует одинаковый порядок вызовов. `useState` и `useRef` отдают содержимое своей ячейки, а `useEffect` сравнивает новые зависимости со старыми и откладывает запуск до конца отрисовки. Очистка вызывается перед повторным запуском и при удалении — та же пара «подписка/отписка», что в настоящих эффектах. Настоящий React ещё и сам планирует перерисовку после `set`, группирует обновления и запускает эффекты асинхронно после отрисовки браузером.
variants:
  - prompt: |
      Напишите логику поиска для поля ввода, как в своём хуке. `createSearch(fetcher, delayMs)` возвращает `search(query)` и `getState()`. Состояние — `{ query, results, loading, error }`. `search(query)` сразу сохраняет `query`; для непустого запроса ставит `loading: true` и через `delayMs` без нового ввода (debounce) вызывает `fetcher(query)` — промис массива строк; применяется **только ответ на последний запрос**: `results`, `loading: false`, `error: null`; при ошибке — `results: []`, `loading: false`, `error` — текст ошибки. Пустой запрос сразу сбрасывает состояние в `{ query: "", results: [], loading: false, error: null }` и отменяет ожидание. Время виртуальное.
    starter: |
      interface SearchState {
        query: string;
        results: string[];
        loading: boolean;
        error: string | null;
      }

      function createSearch(fetcher: (query: string) => Promise<string[]>, delayMs: number) {
        return {
          search(query: string): void {
          },
          getState(): SearchState {
          },
        };
      }
    tests: |
      const sleep = (ms: number) => new Promise(resolve => setTimeout(resolve, ms));
      const calls: string[] = [];
      const fetcher = (q: string) => {
        calls.push(q);
        return new Promise<string[]>((resolve, reject) =>
          setTimeout(() => (q === "err" ? reject(new Error("Сервер недоступен")) : resolve([q + "1", q + "2"])), q === "a" ? 500 : 100));
      };
      const s = createSearch(fetcher, 300);
      s.search("к");
      s.search("ко");
      s.search("кот");
      assert.equal([s.getState().query, s.getState().loading], ["кот", true]);
      await sleep(450);
      assert.equal(calls, ["кот"]);
      assert.equal(s.getState(), { query: "кот", results: ["кот1", "кот2"], loading: false, error: null });
      s.search("a");
      await sleep(310);
      s.search("ab");
      await sleep(450);
      assert.equal(s.getState().results, ["ab1", "ab2"]);
      await sleep(500);
      assert.equal(s.getState().results, ["ab1", "ab2"]);
      s.search("err");
      await sleep(450);
      assert.equal(s.getState(), { query: "err", results: [], loading: false, error: "Сервер недоступен" });
      s.search("x");
      s.search("");
      await sleep(500);
      assert.equal(s.getState(), { query: "", results: [], loading: false, error: null });
      assert.equal(calls, ["кот", "a", "ab", "err"]);
    solution: |
      interface SearchState {
        query: string;
        results: string[];
        loading: boolean;
        error: string | null;
      }

      function createSearch(fetcher: (query: string) => Promise<string[]>, delayMs: number) {
        let state: SearchState = { query: "", results: [], loading: false, error: null };
        let timer: ReturnType<typeof setTimeout> | undefined;
        let latest = 0;

        return {
          search(query: string): void {
            clearTimeout(timer);
            const request = ++latest;
            if (query === "") {
              state = { query: "", results: [], loading: false, error: null };
              return;
            }
            state = { ...state, query, loading: true };
            timer = setTimeout(() => {
              fetcher(query).then(
                results => {
                  if (request === latest) state = { query, results, loading: false, error: null };
                },
                error => {
                  if (request === latest) state = { query, results: [], loading: false, error: error.message };
                });
            }, delayMs);
          },
          getState(): SearchState {
            return state;
          },
        };
      }
    explain: |
      Задержка (debounce) убирает запросы на каждую букву, а номер запроса защищает от гонки: ответ на «a» пришёл позже ответа на «ab» и проигнорирован. В хуке на React то же делают эффект с зависимостью от запроса и очистка, которая отменяет таймер и ставит флаг `ignore`. Состояние каждый раз — новый объект, как требует React.
```

```quiz
id: memo-task
type: code
lang: typescript
prompt: |
  Напишите основу мемоизации React. `shallowEqual(a, b)` — объекты с одинаковым набором ключей и равными (`Object.is`) значениями. `memo(render)` — обёртка над функцией-компонентом: вызывает `render(props)`, только если props поверхностно отличаются от прошлых, иначе возвращает прошлый результат; у обёртки есть свойство `renders` — сколько раз реально вызван `render`. `useMemoCell()` — ячейка для `useMemo`: `get(compute, deps)` пересчитывает значение, только если зависимости изменились (длина или любой элемент по `Object.is`), иначе возвращает запомненное.
starter: |
  function shallowEqual(a: Record<string, unknown>, b: Record<string, unknown>): boolean {
  }

  function memo<P extends Record<string, unknown>, R>(render: (props: P) => R): ((props: P) => R) & { renders: number } {
  }

  function useMemoCell<T>() {
    return {
      get(compute: () => T, deps: unknown[]): T {
      },
    };
  }
tests: |
  assert.ok(shallowEqual({ a: 1, b: "x" }, { b: "x", a: 1 }));
  assert.notOk(shallowEqual({ a: 1 }, { a: 1, b: undefined }));
  assert.notOk(shallowEqual({ list: [1] }, { list: [1] }));
  assert.ok(shallowEqual({ n: NaN }, { n: NaN }));

  const Row = memo((props: { title: string; onSelect: () => void; style?: object }) => `<${props.title}>`);
  const onSelect = () => {};
  Row({ title: "Чай", onSelect });
  Row({ title: "Чай", onSelect });
  assert.equal(Row.renders, 1);
  Row({ title: "Чай", onSelect: () => {} });
  assert.equal(Row.renders, 2);
  Row({ title: "Чай", onSelect, style: { color: "red" } });
  Row({ title: "Чай", onSelect, style: { color: "red" } });
  assert.equal(Row.renders, 4);
  assert.equal(Row({ title: "Кофе", onSelect }), "<Кофе>");

  let computed = 0;
  const cell = useMemoCell<number>();
  const items = [3, 1, 2];
  const sum = () => { computed++; return items.reduce((a, b) => a + b, 0); };
  assert.equal(cell.get(sum, [items, "asc"]), 6);
  cell.get(sum, [items, "asc"]);
  assert.equal(computed, 1);
  cell.get(sum, [items, "desc"]);
  cell.get(sum, [[...items], "desc"]);
  assert.equal(computed, 3);
solution: |
  function shallowEqual(a: Record<string, unknown>, b: Record<string, unknown>): boolean {
    const keysA = Object.keys(a);
    const keysB = Object.keys(b);
    if (keysA.length !== keysB.length) return false;
    return keysA.every(key => Object.prototype.hasOwnProperty.call(b, key) && Object.is(a[key], b[key]));
  }

  function memo<P extends Record<string, unknown>, R>(render: (props: P) => R): ((props: P) => R) & { renders: number } {
    let last: { props: P; result: R } | undefined;
    const wrapped = Object.assign(
      (props: P): R => {
        if (last && shallowEqual(last.props, props)) return last.result;
        wrapped.renders++;
        last = { props, result: render(props) };
        return last.result;
      },
      { renders: 0 });
    return wrapped;
  }

  function useMemoCell<T>() {
    let memory: { value: T; deps: unknown[] } | undefined;
    return {
      get(compute: () => T, deps: unknown[]): T {
        const same = memory !== undefined && memory.deps.length === deps.length
          && deps.every((dep, i) => Object.is(dep, memory!.deps[i]));
        if (!same) memory = { value: compute(), deps };
        return memory!.value;
      },
    };
  }
explain: |
  `React.memo` сравнивает props поверхностно: одинаковые по содержимому, но новые объекты и стрелки считаются изменившимися — отсюда вторая и третья, четвёртая перерисовки. Поэтому мемоизация работает в паре: `useMemo` и `useCallback` в родителе дают стабильные ссылки, а `memo` у ребёнка их сравнивает. Так же сравниваются зависимости эффектов и `useMemo`: копия массива — новая зависимость, даже если элементы те же.
variants:
  - prompt: |
      Напишите мемоизированный селектор, как в Redux Toolkit (reselect). `createSelector(inputs, combine)` — `inputs` массив функций от состояния, `combine` получает их результаты. Возвращённый селектор вызывает `combine`, только если хотя бы один результат входов изменился (`Object.is`) с прошлого вызова; иначе отдаёт прошлый результат — **тот же объект**. У селектора есть свойство `recomputations`.
    starter: |
      function createSelector<S, R>(inputs: ((state: S) => unknown)[], combine: (...values: any[]) => R): ((state: S) => R) & { recomputations: number } {
      }
    tests: |
      interface State { todos: { id: number; done: boolean }[]; filter: "all" | "done"; theme: string }
      const selectVisible = createSelector(
        [(s: State) => s.todos, (s: State) => s.filter],
        (todos: State["todos"], filter: State["filter"]) => (filter === "all" ? todos : todos.filter(t => t.done)));
      const todos = [{ id: 1, done: true }, { id: 2, done: false }];
      const s1: State = { todos, filter: "done", theme: "light" };
      const a = selectVisible(s1);
      assert.equal(a.map(t => t.id), [1]);
      const s2: State = { ...s1, theme: "dark" };
      assert.ok(selectVisible(s2) === a);
      assert.equal(selectVisible.recomputations, 1);
      const s3: State = { ...s2, todos: [...todos, { id: 3, done: true }] };
      assert.equal(selectVisible(s3).map(t => t.id), [1, 3]);
      const s4: State = { ...s3, filter: "all" };
      assert.equal(selectVisible(s4).length, 3);
      assert.equal(selectVisible.recomputations, 3);
    solution: |
      function createSelector<S, R>(inputs: ((state: S) => unknown)[], combine: (...values: any[]) => R): ((state: S) => R) & { recomputations: number } {
        let last: { values: unknown[]; result: R } | undefined;
        const selector = Object.assign(
          (state: S): R => {
            const values = inputs.map(input => input(state));
            if (last && values.every((value, i) => Object.is(value, last!.values[i]))) return last.result;
            selector.recomputations++;
            last = { values, result: combine(...values) };
            return last.result;
          },
          { recomputations: 0 });
        return selector;
      }
    explain: |
      Смена темы не трогает `todos` и `filter`, поэтому отфильтрованный список не пересчитывается и остаётся тем же объектом — компоненты, которые его получают, не перерисуются. Это работает только при неизменяемом состоянии: новые данные — новая ссылка, старые — та же. Внутри компонентов ту же роль играет `useMemo`.
```

::::

::::traps

- **Побочные действия — не в теле компонента**, а в эффектах и обработчиках.
- **Пустой массив — один раз, без массива — каждый раз.**
- **Всё, что подписал эффект, отписывает очистка.**
- **Пропущенная зависимость — устаревшее замыкание.**
- **StrictMode в разработке запускает эффекты дважды** — это проверка очистки.
- **Хуки — только на верхнем уровне**, порядок вызовов одинаковый.
- **`memo` ломают новые объекты и стрелки в props.**
- **`ref.current` не вызывает перерисовку.**
- **Свой хук делит логику, а не состояние.**
- **Ответы старых запросов игнорировать** — флаг или `AbortController` в очистке.

::::

::::summary

```quiz
id: react-hooks-recall
type: recall
prompt: Что нужно знать о хуках React?
answer: |
  **useEffect:** синхронизация с внешним миром после отрисовки; очистка перед повторным запуском и при удалении; зависимости (нет — каждый раз, [] — один раз, [a] — при изменении по Object.is); все используемые значения — в зависимостях; устаревшие замыкания и функциональные обновления; StrictMode монтирует дважды в разработке; эффект не нужен для производных данных и реакции на действия пользователя.
  **useRef:** изменяемый { current } между отрисовками без перерисовки; доступ к DOM; служебные значения.
  **Мемоизация:** перерисовка при изменении состояния, контекста и перерисовке родителя; React.memo (поверхностное сравнение props), useMemo (результат), useCallback (стабильная функция); новые объекты и стрелки в JSX ломают memo; оптимизировать по факту.
  **Правила хуков:** только верхний уровень, только из компонентов и своих хуков; хранение по порядку вызова.
  **Свои хуки и данные:** use-префикс, делят логику, а не состояние; ленивая инициализация useState(() => ...); загрузка данных с защитой от гонки (ignore, AbortController); TanStack Query и SWR; контекст против prop drilling, перерисовывает всех читателей.
  **Middle:** useLayoutEffect до отрисовки браузером; хуки как массив ячеек с указателем.
```

::::

::::test

```quiz
id: test-effect-after
type: choice
part: "useEffect и жизненный цикл"
prompt: "Когда выполняется функция, переданная в useEffect?"
options:
  - "После того как React отрисовал компонент и обновил DOM"
  - "До отрисовки"
  - "Во время вызова компонента"
  - "Только при клике"
answer: 0
explain: |
  Поэтому эффект не задерживает показ интерфейса.
```

```quiz
id: test-cleanup-order
type: choice
part: "useEffect и жизненный цикл"
prompt: "Эффект с зависимостью [roomId] подключается к комнате и возвращает очистку с отключением. roomId сменился с 1 на 2. В каком порядке выполнятся действия?"
options:
  - "Отключение от комнаты 1, затем подключение к комнате 2"
  - "Подключение к 2, затем отключение от 1"
  - "Только подключение к 2"
  - "Отключение от 2, затем подключение к 1"
answer: 0
explain: |
  Очистка видит значения из своей отрисовки, поэтому отключается именно от комнаты 1.
```

```quiz
id: test-no-deps
type: choice
part: "useEffect и жизненный цикл"
prompt: "Эффект без массива зависимостей вызывает setCount(count + 1). Что будет?"
options:
  - "Бесконечный цикл: эффект после каждой отрисовки меняет состояние, что вызывает новую отрисовку"
  - "count увеличится один раз"
  - "Ничего"
  - "React выбросит ошибку при компиляции"
answer: 0
explain: |
  Эффект, меняющий состояние, должен зависеть от чего-то конкретного или не менять то, от чего зависит.
```

```quiz
id: test-no-effect
type: choice
part: "useEffect и жизненный цикл"
prompt: "Нужно показать полное имя из firstName и lastName, которые лежат в состоянии. Как правильно?"
options:
  - "Вычислить при отрисовке: const fullName = `${firstName} ${lastName}`"
  - "Хранить fullName в состоянии и обновлять в useEffect"
  - "Использовать useRef"
  - "Вычислять в useLayoutEffect"
answer: 0
explain: |
  Эффект с дополнительным состоянием даст лишнюю отрисовку и риск рассинхронизации.
```

```quiz
id: test-ref-no-render
type: choice
part: "useRef и мемоизация"
prompt: "Счётчик хранится в useRef, и обработчик клика делает ref.current++. Обновится ли число на экране?"
options:
  - "Нет: изменение ref не вызывает перерисовку; для отображаемых данных нужно состояние"
  - "Да, сразу"
  - "Да, но через секунду"
  - "Будет ошибка"
answer: 0
explain: |
  Значение изменится, но компонент об этом не узнает до следующей отрисовки по другой причине.
```

```quiz
id: test-dom-ref
type: choice
part: "useRef и мемоизация"
prompt: "Как поставить фокус в поле ввода после открытия формы?"
options:
  - "const ref = useRef<HTMLInputElement>(null); <input ref={ref} />; в эффекте ref.current?.focus()"
  - "document.querySelector в теле компонента"
  - "Передать focus={true} в input"
  - "useState с элементом"
answer: 0
explain: |
  ref даёт доступ к DOM-узлу после отрисовки, а эффект выполняется, когда узел уже есть.
```

```quiz
id: test-parent-rerender
type: choice
part: "useRef и мемоизация"
prompt: "Родитель перерисовался, а props дочернего компонента не изменились. Перерисуется ли дочерний компонент без React.memo?"
options:
  - "Да: по умолчанию перерисовка родителя перерисовывает всех детей"
  - "Нет, React сам сравнивает props"
  - "Только если у ребёнка есть состояние"
  - "Только при смене key"
answer: 0
explain: |
  Обычно это дёшево. `React.memo` нужен, когда перерисовка ребёнка заметно дорогая.
```

```quiz
id: test-usecallback
type: choice
part: "useRef и мемоизация"
prompt: "Когда useCallback действительно полезен?"
options:
  - "Когда функция передаётся в компонент с React.memo или стоит в зависимостях эффекта"
  - "Всегда, для каждой функции в компоненте"
  - "Когда функция асинхронная"
  - "Никогда"
answer: 0
explain: |
  В остальных случаях `useCallback` только добавляет работу на сравнение зависимостей.
```

```quiz
id: test-hook-in-loop
type: choice
part: "useRef и мемоизация"
prompt: "Можно ли вызывать useState в цикле for по массиву полей формы?"
options:
  - "Нет: длина массива может измениться, и порядок хуков сдвинется; используют одно состояние-объект или выносят строку в компонент"
  - "Да, если массив не пустой"
  - "Да, всегда"
  - "Только в useEffect"
answer: 0
explain: |
  Хуки вызываются одинаковое число раз в одинаковом порядке при каждой отрисовке.
```

```quiz
id: test-custom-hook-name
type: choice
part: "Свои хуки и данные"
prompt: "Почему имя своего хука должно начинаться с use?"
options:
  - "По этому соглашению линтер находит хуки и проверяет правила их вызова"
  - "Иначе функция не сможет вызывать useState"
  - "React находит хуки по имени во время работы"
  - "Это требование TypeScript"
answer: 0
explain: |
  Технически это обычная функция, но правила хуков проверяются по имени.
```

```quiz
id: test-react-query
type: choice
part: "Свои хуки и данные"
prompt: "Что дают библиотеки вроде TanStack Query по сравнению с fetch в useEffect?"
options:
  - "Кэш ответов, повторы при ошибках, отмену устаревших запросов, обновление данных и общий кэш между компонентами"
  - "Более быстрый fetch"
  - "Отказ от промисов"
  - "Запросы без сервера"
answer: 0
explain: |
  Всё это пришлось бы писать вручную поверх эффектов.
```

```quiz
id: test-prop-drilling
type: choice
part: "Свои хуки и данные"
prompt: "Что такое prop drilling и чем его заменяют?"
options:
  - "Передача props через много промежуточных компонентов, которым они не нужны; заменяют контекстом или хранилищем состояния"
  - "Изменение props в дочернем компоненте"
  - "Передача функции через props"
  - "Ошибка компиляции JSX"
answer: 0
explain: |
  Контекст делает значение доступным всему поддереву без явной передачи.
```

```quiz
id: test-layout-effect
type: choice
part: "Свои хуки и данные"
level: middle
prompt: "Когда выбрать useLayoutEffect вместо useEffect?"
options:
  - "Когда нужно измерить DOM и сразу изменить раскладку до того, как браузер покажет кадр, чтобы не было мигания"
  - "Для загрузки данных"
  - "Всегда, он быстрее"
  - "Для подписки на события окна"
answer: 0
explain: |
  `useLayoutEffect` блокирует отрисовку, поэтому по умолчанию используют `useEffect`.
```

```quiz
id: test-hooks-slots
type: choice
part: "Свои хуки и данные"
level: middle
prompt: "Компонент вызывает useState, useRef, useEffect. При следующей отрисовке из-за условия первый useState не вызвался. Что получит useRef?"
options:
  - "Ячейку, где раньше лежало состояние useState: хуки сопоставляются по порядку, и данные перепутаются"
  - "Свою прежнюю ячейку"
  - "Новый объект { current }"
  - "undefined"
answer: 0
explain: |
  В разработке React заметит изменение числа хуков и сообщит об ошибке.
```

::::
