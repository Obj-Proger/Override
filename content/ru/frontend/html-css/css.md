---
id: fe.htmlcss.css
title: CSS, каскад и раскладка
level: junior
tracks: [frontend, fullstack]
minutes: 45
order: 2
requires: [fe.htmlcss.html]
quickCheck: [specificity, box-sizing, flex-axis, rem-em]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-not-applied
type: choice
prompt: "Вы пишете .title { color: red; }, но заголовок остаётся синим. В инструментах разработчика правило видно зачёркнутым. Что это значит?"
options:
  - "Другое правило для этого элемента победило в каскаде: оно специфичнее, важнее или идёт позже"
  - "Браузер не поддерживает красный цвет"
  - "Файл стилей не загрузился"
  - "В CSS ошибка синтаксиса во всём файле"
answer: 0
explain: |
  Когда несколько правил задают одно свойство, браузер выбирает одно по правилам каскада. Проигравшие показываются зачёркнутыми.
```

::::

::::part Селекторы и каскад

### Правило CSS

```css
.card .title {      /* селектор: какие элементы */
  color: #333;      /* объявление: свойство и значение */
  font-size: 1.25rem;
}
```

Подключают стили файлом (`<link rel="stylesheet">`), блоком `<style>` или атрибутом `style` у элемента (последнее — только в крайних случаях).

### Селекторы

| Селектор | Что выбирает |
|---|---|
| `p` | все элементы `p` |
| `.card` | элементы с классом `card` |
| `#main` | элемент с `id="main"` |
| `[type="email"]` | по атрибуту |
| `.card p` | `p` где угодно внутри `.card` (потомок) |
| `.card > p` | `p` — прямой ребёнок `.card` |
| `h2 + p` | `p` сразу после `h2` |
| `a:hover`, `input:focus`, `li:first-child` | псевдоклассы: состояние и положение |
| `p::first-line`, `.icon::before` | псевдоэлементы: часть элемента или созданное содержимое |

На практике стилизуют **по классам**: они переиспользуются и имеют предсказуемую специфичность. `id` в стилях — редкость.

### Каскад

Если несколько правил задают одно свойство одному элементу, побеждает одно. Порядок проверки:

1. **Важность**: объявление с `!important` побеждает обычные.
2. **Специфичность** селектора: более точный побеждает.
3. **Порядок**: при равенстве побеждает то, что объявлено **позже**.

Стиль в атрибуте `style` побеждает любые селекторы из файлов (кроме `!important`).

### Специфичность

Специфичность считается тройкой чисел **(a, b, c)** и сравнивается слева направо:

- **a** — число `#id`;
- **b** — число классов, атрибутов и псевдоклассов (`.x`, `[type]`, `:hover`);
- **c** — число тегов и псевдоэлементов (`p`, `::before`).

| Селектор | Специфичность |
|---|---|
| `p` | (0, 0, 1) |
| `.title` | (0, 1, 0) |
| `.card .title` | (0, 2, 0) |
| `#main p` | (1, 0, 1) |
| `nav ul li a:hover` | (0, 1, 4) |

Один `id` сильнее любого числа классов: (1, 0, 0) > (0, 15, 0). Универсальный селектор `*` и комбинаторы (`>`, `+`, пробел) специфичность не добавляют.

`!important` ломает обычный порядок, и чтобы его перебить, нужен ещё один `!important`. Поэтому его используют только в крайнем случае.

### Наследование

Некоторые свойства **наследуются** от родителя: в основном текстовые — `color`, `font-*`, `line-height`, `text-align`. Другие — нет: `margin`, `padding`, `border`, `width`, `background`. Поэтому `color` достаточно задать у `body`. Значения `inherit` и `initial` явно берут значение родителя или исходное.

```quiz
id: specificity
type: choice
prompt: "Для одного элемента заданы #menu a { color: red } и .nav .item .link { color: blue }. Какого цвета будет ссылка?"
options:
  - "Красного: (1, 0, 1) больше, чем (0, 3, 0), потому что один id сильнее любого числа классов"
  - "Синего: в нём три класса"
  - "Синего: правило длиннее"
  - "Зависит от порядка в файле"
answer: 0
explain: |
  Специфичность сравнивается слева направо: сначала число id, потом классов, потом тегов. Порядок важен только при равной специфичности.
variants:
  - prompt: "Два правила .title { color: red } и .title { color: green } идут в файле одно за другим. Какого цвета будет заголовок?"
    options:
      - "Зелёного: специфичность равна, побеждает объявленное позже"
      - "Красного: первое правило главнее"
      - "Смешанного"
      - "Цвет по умолчанию"
    explain: |
      При равной важности и специфичности решает порядок.
```

```quiz
id: inherit
type: multi
prompt: Какие свойства наследуются потомками по умолчанию?
options:
  - "color"
  - "font-family"
  - "margin"
  - "border"
  - "line-height"
answer: [0, 1, 4]
explain: |
  Наследуются в основном свойства текста. Отступы, рамки, размеры и фон — нет.
```

```quiz
id: child-vs-descendant
type: choice
prompt: Чем селектор .menu > li отличается от .menu li?
options:
  - "> выбирает только прямых детей, пробел — потомков на любой глубине"
  - "Ничем"
  - "> выбирает только первый li"
  - "Пробел выбирает только прямых детей"
answer: 0
explain: |
  Во вложенном меню `.menu li` заденет и пункты подменю.
```

::::

::::part Блочная модель и единицы

### Блочная модель

Каждый элемент — прямоугольник из слоёв, изнутри наружу:

1. **content** — содержимое;
2. **padding** — внутренний отступ (фон под ним есть);
3. **border** — рамка;
4. **margin** — внешний отступ (прозрачный).

### box-sizing

По умолчанию (`box-sizing: content-box`) свойство `width` задаёт ширину **только содержимого**. Блок `width: 200px; padding: 20px; border: 2px` на странице займёт 200 + 2×20 + 2×2 = **244 px**.

С `box-sizing: border-box` `width` включает padding и border: блок займёт ровно **200 px**, а на содержимое останется 156. Так считать проще, поэтому почти в каждом проекте пишут:

```css
*, *::before, *::after { box-sizing: border-box; }
```

### Схлопывание margin

Вертикальные margin соседних блоков **схлопываются**: между блоком с `margin-bottom: 20px` и следующим с `margin-top: 30px` будет 30 px, а не 50 — берётся больший. Горизонтальные margin и элементы во flex- и grid-контейнерах не схлопываются.

### display

| Значение | Поведение |
|---|---|
| `block` | на всю ширину, с новой строки |
| `inline` | в строке; `width`, `height` и вертикальные margin не работают |
| `inline-block` | в строке, но с размерами |
| `none` | элемента нет: место не занимает, диктор не видит |
| `flex`, `grid` | контейнер раскладки для детей |

`visibility: hidden` прячет элемент, но **оставляет его место**.

### Единицы

- `px` — пиксели CSS;
- `%` — от размера родителя;
- `em` — от размера шрифта **самого элемента** (для `font-size` — от родителя), поэтому вложенные `em` перемножаются;
- `rem` — от размера шрифта **корня** (`html`), по умолчанию 16 px: `1.5rem` = 24 px. Пользователь, увеличивший шрифт в браузере, увеличит и всё в `rem`;
- `vw`, `vh` — 1 % ширины и высоты окна.

Размеры шрифтов и отступов удобно задавать в `rem`, рамки — в `px`.

### position

- `static` — по умолчанию, в потоке;
- `relative` — в потоке, но сдвигается `top/left` относительно своего места; становится опорой для `absolute`-детей;
- `absolute` — вынут из потока, позиционируется относительно ближайшего предка с `position`, отличным от `static`;
- `fixed` — относительно окна, не прокручивается;
- `sticky` — ведёт себя как обычный, пока при прокрутке не дойдёт до порога, потом «прилипает».

`z-index` задаёт порядок по оси к зрителю для позиционированных элементов.

```quiz
id: box-sizing
type: input
prompt: "Блок с width: 300px; padding: 10px; border: 5px solid; и box-sizing: content-box. Какую ширину в пикселях он займёт на странице (без margin)? Введите число."
answer: "330"
explain: |
  300 + 2 × 10 + 2 × 5 = 330. С `border-box` было бы ровно 300.
variants:
  - prompt: "Блок с width: 300px; padding: 10px; border: 5px solid; и box-sizing: border-box. Сколько пикселей ширины останется на содержимое? Введите число."
    answer: "270"
    explain: |
      `border-box` включает padding и border в `width`: 300 − 2 × 10 − 2 × 5 = 270.
```

```quiz
id: rem-em
type: choice
prompt: "У html размер шрифта 16px, у родителя .box — font-size: 20px. Чему равно 2rem внутри .box?"
options:
  - "32px: rem считается от шрифта корня, а не родителя"
  - "40px"
  - "20px"
  - "2px"
answer: 0
explain: |
  `2em` для отступа элемента со шрифтом 20 px дало бы 40 px. `rem` не зависит от вложенности.
variants:
  - prompt: "У html шрифт 16px. У .list — font-size: 1.5em, внутри у вложенного .list тоже 1.5em. Какой размер шрифта у внутреннего списка?"
    options:
      - "36px: em для font-size считается от родителя, поэтому 16 × 1.5 × 1.5"
      - "24px"
      - "16px"
      - "48px"
    explain: |
      Вложенные `em` перемножаются — частая неожиданность. С `rem` у обоих было бы 24 px.
```

```quiz
id: display-none
type: choice
prompt: "Чем display: none отличается от visibility: hidden?"
options:
  - "display: none убирает элемент полностью, он не занимает места; visibility: hidden прячет, но место остаётся"
  - "Ничем"
  - "visibility: hidden удаляет элемент из DOM"
  - "display: none делает элемент прозрачным, но кликабельным"
answer: 0
explain: |
  Оба способа прячут элемент и от дикторов.
```

```quiz
id: margin-collapse
type: input
prompt: "У первого блока margin-bottom: 24px, у следующего за ним margin-top: 16px. Оба — обычные блоки в потоке. Какое расстояние между ними в пикселях? Введите число."
answer: "24"
explain: |
  Вертикальные margin соседних блоков схлопываются: берётся больший. Во flex- и grid-контейнере было бы 40.
```

::::

::::part Flexbox, Grid и адаптивность

### Flexbox

`display: flex` раскладывает детей **в одну линию** вдоль главной оси:

```css
.toolbar {
  display: flex;
  flex-direction: row;          /* главная ось: row (по умолчанию) или column */
  justify-content: space-between; /* вдоль главной оси */
  align-items: center;          /* поперёк главной оси */
  gap: 8px;                     /* промежутки между элементами */
  flex-wrap: wrap;              /* переносить на новую строку */
}
```

- `justify-content` — распределение **по главной оси**: `flex-start`, `center`, `space-between`, `space-around`.
- `align-items` — выравнивание **по поперечной оси**: `stretch` (по умолчанию), `center`, `flex-start`.
- При `flex-direction: column` оси меняются местами: `justify-content` двигает по вертикали.

Свойства элементов:

- `flex-grow` — какую долю **свободного места** забрать: у элементов с `1` и `2` свободное место делится 1 : 2;
- `flex-shrink` — насколько сжиматься, если места мало;
- `flex-basis` — исходный размер до распределения;
- `flex: 1` — сокращение `1 1 0`: элементы делят место поровну.

Классика — центрирование: `display: flex; justify-content: center; align-items: center;`.

### Grid

`display: grid` — двумерная раскладка: строки и столбцы.

```css
.layout {
  display: grid;
  grid-template-columns: 240px 1fr;  /* боковая панель и остальное */
  grid-template-rows: auto 1fr auto;
  gap: 16px;
}
.cards {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
}
```

- `fr` — доля свободного места;
- `repeat(auto-fill, minmax(200px, 1fr))` — столько колонок не уже 200 px, сколько влезет: адаптивная сетка карточек без медиазапросов;
- элемент можно растянуть: `grid-column: 1 / 3`.

**Flex — для одномерного** (панель кнопок, строка меню), **Grid — для двумерного** (раскладка страницы, сетка карточек).

### Адаптивность

**Медиазапросы** включают стили по условию:

```css
.layout { grid-template-columns: 1fr; }
@media (min-width: 768px) {
  .layout { grid-template-columns: 240px 1fr; }
}
```

Подход **mobile first**: базовые стили — для телефона, медиазапросы `min-width` добавляют раскладку для широких экранов. Ещё: `max-width: 100%` для картинок, относительные единицы, `prefers-color-scheme: dark` для тёмной темы.

### Пользовательские свойства

```css
:root { --accent: #3949ac; }
.button { background: var(--accent); }
[data-theme="dark"] { --accent: #8c9eff; }
```

Переменные CSS наследуются и меняются во время работы: так делают темы.

:::level middle

### Организация стилей

Глобальная природа CSS — главная проблема больших проектов: правило в одном месте ломает другое. Подходы:

- **БЭМ** — соглашение об именах `block__element--modifier` (`card__title--large`): плоская специфичность из одного класса;
- **CSS-модули** и scoped-стили компонентов — сборщик делает имена классов уникальными;
- **утилитарные классы** (Tailwind): `class="flex gap-2 p-4"`;
- каскадные слои `@layer` и `:where()` (специфичность 0) управляют приоритетами явно.

### Контекст наложения

`z-index` работает внутри **контекста наложения**. Его создают, например, `position` с `z-index`, `opacity` меньше 1, `transform`. Элемент с `z-index: 9999` внутри родителя с `transform` не поднимется над соседом этого родителя — частая загадка «почему z-index не работает».

```quiz
id: stacking-context
type: choice
prompt: У выпадающего меню z-index 9999, но оно оказывается под соседним блоком. У родителя меню есть transform. В чём причина?
options:
  - "transform создаёт у родителя свой контекст наложения: z-index меню сравнивается только внутри него"
  - "z-index больше 1000 не работает"
  - "Меню нужен display: block"
  - "Нужно добавить !important"
answer: 0
explain: |
  Порядок родителя среди соседей определяет, где окажется всё его содержимое.
```

:::

```quiz
id: flex-axis
type: choice
prompt: "У контейнера display: flex; flex-direction: column. Какое свойство выровняет детей по горизонтали по центру?"
options:
  - "align-items: center — при column поперечная ось горизонтальная"
  - "justify-content: center"
  - "text-align: center"
  - "vertical-align: middle"
answer: 0
explain: |
  `justify-content` работает по главной оси, а при `column` она вертикальная.
variants:
  - prompt: "У контейнера display: flex (направление по умолчанию). Какое свойство распределит элементы по горизонтали с равными промежутками между ними, прижав крайние к краям?"
    options:
      - "justify-content: space-between"
      - "align-items: space-between"
      - "flex-wrap: wrap"
      - "gap: auto"
    explain: |
      По умолчанию главная ось горизонтальна, а распределением по ней управляет `justify-content`.
```

```quiz
id: flex-grow
type: input
prompt: "В flex-контейнере шириной 600px два элемента с flex-basis: 100px; у первого flex-grow: 1, у второго flex-grow: 3. Отступов, рамок и gap нет. Какой ширины станет второй элемент? Введите число в пикселях."
answer: "400"
explain: |
  Свободно 600 − 200 = 400 px, они делятся 1 : 3, то есть 100 и 300. Второй: 100 + 300 = 400.
```

```quiz
id: grid-vs-flex
type: choice
prompt: Что лучше подходит для раскладки страницы с шапкой, боковой панелью, содержимым и подвалом?
options:
  - "Grid: раскладка двумерная, строки и столбцы"
  - "Flex: только он умеет столбцы"
  - "position: absolute для каждого блока"
  - "Таблица table"
answer: 0
explain: |
  Flex удобен для одной линии элементов, Grid — для сетки.
```

::::

::::practice

```quiz
id: specificity-task
type: code
lang: javascript
prompt: |
  Напишите `specificity(selector)` — специфичность простого селектора как массив `[a, b, c]`. Селектор разбивается на части по пробелам и комбинаторам `>`, `+`, `~`. В каждой части: `#имя` даёт +1 к `a`; `.имя`, `[атрибут]` и псевдокласс `:имя` дают +1 к `b`; псевдоэлемент `::имя` и имя тега в начале части — +1 к `c`; `*` ничего не даёт. И `compareSpecificity(x, y)` — отрицательное число, ноль или положительное, как у сортировки, по массивам `[a, b, c]`.
starter: |
  function specificity(selector) {
  }

  function compareSpecificity(x, y) {
  }
tests: |
  assert.equal(specificity("p"), [0, 0, 1]);
  assert.equal(specificity(".card .title"), [0, 2, 0]);
  assert.equal(specificity("#main > p.lead"), [1, 1, 1]);
  assert.equal(specificity("nav ul li a:hover"), [0, 1, 4]);
  assert.equal(specificity('input[type="email"]:focus::placeholder'), [0, 2, 2]);
  assert.equal(specificity("* + *"), [0, 0, 0]);
  assert.ok(compareSpecificity([1, 0, 0], [0, 15, 0]) > 0);
  assert.ok(compareSpecificity([0, 1, 2], [0, 2, 0]) < 0);
  assert.equal(compareSpecificity([0, 1, 1], [0, 1, 1]), 0);
solution: |
  function specificity(selector) {
    const result = [0, 0, 0];
    const parts = selector.trim().split(/\s*[>+~]\s*|\s+/).filter(Boolean);
    for (const part of parts) {
      const tokens = part.match(/::[\w-]+|:[\w-]+|#[\w-]+|\.[\w-]+|\[[^\]]*\]|^[a-zA-Z][\w-]*|\*/g) || [];
      for (const token of tokens) {
        if (token.startsWith("#")) result[0]++;
        else if (token.startsWith("::")) result[2]++;
        else if (token.startsWith(".") || token.startsWith("[") || token.startsWith(":")) result[1]++;
        else if (token !== "*") result[2]++;
      }
    }
    return result;
  }

  function compareSpecificity(x, y) {
    for (let i = 0; i < 3; i++) {
      if (x[i] !== y[i]) return x[i] - y[i];
    }
    return 0;
  }
explain: |
  Сравнение идёт слева направо, как у чисел в разных разрядах, но без переноса: пятнадцать классов не «переполняются» в один id. Псевдоэлемент `::placeholder` проверяется раньше псевдокласса, иначе `::` попал бы в класс `b`. Псевдоклассы `:not()`, `:is()` и `:where()` считаются по особым правилам — здесь их нет.
variants:
  - prompt: |
      Напишите `cascade(declarations)` — какое объявление свойства победит в каскаде. Объявление: `{ value, specificity: [a, b, c], important, order, inline }`. Правила по старшинству: `important: true` важнее обычных; затем `inline: true` (атрибут `style`) важнее любых селекторов; затем специфичность — больше побеждает (сравнение слева направо); затем `order` — больше (объявлено позже) побеждает. Вернуть `value` победителя или `undefined` для пустого списка.
    starter: |
      function cascade(declarations) {
      }
    tests: |
      assert.equal(cascade([
        { value: "red", specificity: [1, 0, 1], important: false, order: 1, inline: false },
        { value: "blue", specificity: [0, 3, 0], important: false, order: 2, inline: false },
      ]), "red");
      assert.equal(cascade([
        { value: "red", specificity: [0, 1, 0], important: false, order: 1, inline: false },
        { value: "green", specificity: [0, 1, 0], important: false, order: 2, inline: false },
      ]), "green");
      assert.equal(cascade([
        { value: "inline", specificity: [0, 0, 0], important: false, order: 1, inline: true },
        { value: "id", specificity: [1, 0, 0], important: false, order: 2, inline: false },
      ]), "inline");
      assert.equal(cascade([
        { value: "inline", specificity: [0, 0, 0], important: false, order: 3, inline: true },
        { value: "tag!", specificity: [0, 0, 1], important: true, order: 1, inline: false },
      ]), "tag!");
      assert.equal(cascade([]), undefined);
    solution: |
      function compare(x, y) {
        if (x.important !== y.important) return x.important ? 1 : -1;
        if (x.inline !== y.inline) return x.inline ? 1 : -1;
        for (let i = 0; i < 3; i++) {
          if (x.specificity[i] !== y.specificity[i]) return x.specificity[i] - y.specificity[i];
        }
        return x.order - y.order;
      }

      function cascade(declarations) {
        let winner;
        for (const declaration of declarations) {
          if (winner === undefined || compare(declaration, winner) > 0) winner = declaration;
        }
        return winner?.value;
      }
    explain: |
      Специфичность важнее порядка, а `!important` важнее всего — даже атрибута `style`. Поэтому `!important` так трудно перебить: нужен ещё один `!important` с большей специфичностью. Браузер решает это для каждого свойства каждого элемента; панель Styles в инструментах разработчика показывает результат с зачёркнутыми проигравшими.
```

```quiz
id: flex-task
type: code
lang: javascript
prompt: |
  Напишите `flexSizes(containerWidth, items, gap = 0)` — ширины элементов flex-контейнера в одну строку. Элемент: `{ basis, grow = 0, shrink = 1 }`. Свободное место — ширина контейнера минус сумма `basis` и промежутков (`gap` между соседями). Если оно положительное, оно делится пропорционально `grow` (у кого `grow` 0, тот не растёт; если все 0 — никто). Если отрицательное, нехватка распределяется пропорционально `shrink × basis`. Вернуть массив ширин, округлённых до сотых (`Math.round(x * 100) / 100`).
starter: |
  function flexSizes(containerWidth, items, gap = 0) {
  }
tests: |
  assert.equal(flexSizes(600, [{ basis: 100, grow: 1 }, { basis: 100, grow: 3 }]), [200, 400]);
  assert.equal(flexSizes(600, [{ basis: 100 }, { basis: 100 }]), [100, 100]);
  assert.equal(flexSizes(320, [{ basis: 0, grow: 1 }, { basis: 0, grow: 1 }, { basis: 0, grow: 1 }], 10), [100, 100, 100]);
  assert.equal(flexSizes(300, [{ basis: 200 }, { basis: 200 }]), [150, 150]);
  assert.equal(flexSizes(300, [{ basis: 300 }, { basis: 100, shrink: 0 }]), [200, 100]);
  assert.equal(flexSizes(250, [{ basis: 100, grow: 1 }, { basis: 100, grow: 2 }]), [116.67, 133.33]);
solution: |
  function flexSizes(containerWidth, items, gap = 0) {
    const basisTotal = items.reduce((sum, item) => sum + item.basis, 0);
    const free = containerWidth - basisTotal - gap * Math.max(0, items.length - 1);
    const round = x => Math.round(x * 100) / 100;

    if (free >= 0) {
      const growTotal = items.reduce((sum, item) => sum + (item.grow ?? 0), 0);
      return items.map(item => round(item.basis + (growTotal > 0 ? free * (item.grow ?? 0) / growTotal : 0)));
    }

    const weight = item => (item.shrink ?? 1) * item.basis;
    const shrinkTotal = items.reduce((sum, item) => sum + weight(item), 0);
    return items.map(item => round(item.basis + (shrinkTotal > 0 ? free * weight(item) / shrinkTotal : 0)));
  }
explain: |
  `flex-grow` делит не всю ширину, а только **свободное** место после `flex-basis`: поэтому `flex: 1` (у него `basis: 0`) даёт равные колонки, а `flex-grow: 1` с разными `basis` — нет. Сжатие учитывает размер: большой элемент отдаёт больше. `shrink: 0` запрещает сжиматься — так делают иконки, которые не должны сплющиваться. Настоящий алгоритм ещё учитывает `min-width`, здесь его нет.
variants:
  - prompt: |
      Напишите `gridColumns(containerWidth, minWidth, gap)` — сколько колонок получится у `grid-template-columns: repeat(auto-fill, minmax(minWidth, 1fr))` и какой они будут ширины. Колонок столько, сколько влезает: `n` колонок требуют `n × minWidth + (n − 1) × gap` пикселей; минимум одна. Ширина колонки — `(containerWidth − (n − 1) × gap) / n`, округлённая до сотых. Вернуть `{ columns, width }`. И `breakpoint(minWidth, gap, columns)` — минимальная ширина контейнера для указанного числа колонок.
    starter: |
      function gridColumns(containerWidth, minWidth, gap) {
      }

      function breakpoint(minWidth, gap, columns) {
      }
    tests: |
      assert.equal(gridColumns(1000, 200, 16), { columns: 4, width: 238 });
      assert.equal(gridColumns(375, 200, 16), { columns: 1, width: 375 });
      assert.equal(gridColumns(150, 200, 16), { columns: 1, width: 150 });
      assert.equal(gridColumns(416, 200, 16), { columns: 2, width: 200 });
      assert.equal(gridColumns(415, 200, 16), { columns: 1, width: 415 });
      assert.equal(breakpoint(200, 16, 3), 632);
    solution: |
      function breakpoint(minWidth, gap, columns) {
        return columns * minWidth + (columns - 1) * gap;
      }

      function gridColumns(containerWidth, minWidth, gap) {
        let columns = 1;
        while (breakpoint(minWidth, gap, columns + 1) <= containerWidth) columns++;
        const width = Math.round((containerWidth - (columns - 1) * gap) / columns * 100) / 100;
        return { columns, width };
      }
    explain: |
      Одна строка CSS заменяет несколько медиазапросов: число колонок само подстраивается под ширину. На телефоне шириной 375 px — одна колонка, на 416 px — уже две. Если контейнер уже минимума, колонка всё равно одна, просто сжатая.
```

::::

::::traps

- **Специфичность важнее порядка**, порядок решает только при равенстве.
- **Один id сильнее любого числа классов.**
- **`!important` перебивается только `!important`.**
- **`width` по умолчанию без padding и border** — `box-sizing: border-box`.
- **Вертикальные margin схлопываются** (кроме flex и grid).
- **`em` перемножаются при вложенности**, `rem` — нет.
- **`justify-content` — по главной оси**, при `column` она вертикальная.
- **`flex-grow` делит свободное место**, а не всю ширину.
- **`display: none` убирает место, `visibility: hidden` — нет.**

::::

::::summary

```quiz
id: css-recall
type: recall
prompt: Что нужно знать о CSS?
answer: |
  **Селекторы:** тег, класс, id, атрибут, потомок и `>`, `+`, псевдоклассы и псевдоэлементы; стилизуют по классам.
  **Каскад:** важность (`!important`) → инлайн → специфичность (a: id, b: классы/атрибуты/псевдоклассы, c: теги/псевдоэлементы) → порядок. Наследуются свойства текста.
  **Блочная модель:** content, padding, border, margin; `box-sizing: border-box`; схлопывание вертикальных margin; display (block, inline, inline-block, none, flex, grid), visibility.
  **Единицы и позиционирование:** px, %, em (от шрифта элемента/родителя, перемножаются), rem (от корня), vw/vh; position static/relative/absolute/fixed/sticky, z-index.
  **Раскладка:** flex — одна ось: justify-content (главная), align-items (поперечная), gap, flex-grow/shrink/basis, `flex: 1`; grid — строки и столбцы, fr, `repeat(auto-fill, minmax())`; медиазапросы и mobile first; переменные CSS.
  **Middle:** БЭМ, CSS-модули, утилитарные классы, `@layer`, `:where()`; контекст наложения и z-index.
```

::::

::::test

```quiz
id: test-class-vs-id
type: choice
part: "Селекторы и каскад"
prompt: Почему стили обычно пишут по классам, а не по id?
options:
  - "Классы переиспользуются и дают умеренную специфичность, а стиль по id трудно перебить и он привязан к одному элементу"
  - "id не поддерживаются в CSS"
  - "Классы работают быстрее"
  - "id нельзя писать в HTML"
answer: 0
explain: |
  Высокая специфичность заставляет перебивать её ещё более специфичными селекторами — так стили и превращаются в хаос.
```

```quiz
id: test-pseudo
type: choice
part: "Селекторы и каскад"
prompt: Чем :hover отличается от ::before?
options:
  - ":hover — псевдокласс, состояние элемента; ::before — псевдоэлемент, создаваемое содержимое перед элементом"
  - "Это одно и то же"
  - "::before срабатывает при наведении"
  - ":hover добавляет текст"
answer: 0
explain: |
  Псевдоэлементы пишут с двумя двоеточиями, псевдоклассы — с одним.
```

```quiz
id: test-inline-style
type: choice
part: "Селекторы и каскад"
prompt: "Что победит — style=\"color: red\" у элемента или #id { color: blue } в файле стилей?"
options:
  - "Атрибут style: он важнее любых селекторов, если у правила нет !important"
  - "#id: специфичность (1, 0, 0) выше"
  - "То, что загрузилось позже"
  - "Цвет по умолчанию"
answer: 0
explain: |
  Стиль в атрибуте перебивается только объявлением с `!important`.
```

```quiz
id: test-specificity-tag
type: choice
part: "Селекторы и каскад"
prompt: Какая специфичность у селектора ul li a?
options:
  - "(0, 0, 3)"
  - "(0, 3, 0)"
  - "(3, 0, 0)"
  - "(0, 0, 1)"
answer: 0
explain: |
  Три тега — три единицы в последнем разряде. Пробелы-комбинаторы не считаются.
```

```quiz
id: test-relative-absolute
type: choice
part: "Блочная модель и единицы"
prompt: "Относительно чего позиционируется элемент с position: absolute?"
options:
  - "Относительно ближайшего предка, у которого position не static; если такого нет — относительно начального блока страницы"
  - "Всегда относительно окна"
  - "Относительно своего обычного места"
  - "Относительно соседнего элемента"
answer: 0
explain: |
  Поэтому родителю обычно ставят `position: relative`.
```

```quiz
id: test-sticky
type: choice
part: "Блочная модель и единицы"
prompt: "Как ведёт себя элемент с position: sticky; top: 0?"
options:
  - "Прокручивается как обычный, пока не дойдёт до верха области прокрутки, затем прилипает к ней"
  - "Всегда закреплён у верха окна"
  - "Вынут из потока"
  - "Не прокручивается никогда"
answer: 0
explain: |
  Так делают липкие шапки таблиц и заголовки разделов.
```

```quiz
id: test-inline-width
type: choice
part: "Блочная модель и единицы"
prompt: "Почему width: 200px не действует на элемент span?"
options:
  - "span строчный: у inline-элементов width и height не работают; нужен inline-block или block"
  - "span не поддерживает CSS"
  - "Нужно писать 200 без px"
  - "width работает только в процентах"
answer: 0
explain: |
  Строчный элемент занимает ширину своего содержимого.
```

```quiz
id: test-rem-access
type: choice
part: "Блочная модель и единицы"
prompt: Почему размеры шрифтов советуют задавать в rem, а не в px?
options:
  - "Если пользователь увеличит шрифт в настройках браузера, размеры в rem увеличатся вместе с ним"
  - "rem работает быстрее"
  - "px не поддерживаются на телефонах"
  - "rem всегда равен 10px"
answer: 0
explain: |
  `rem` считается от шрифта корня, который зависит от настроек пользователя.
```

```quiz
id: test-center
type: choice
part: "Flexbox, Grid и адаптивность"
prompt: Как отцентрировать элемент внутри контейнера по горизонтали и вертикали?
options:
  - "У контейнера display: flex; justify-content: center; align-items: center"
  - "margin: center"
  - "text-align: middle"
  - "position: center"
answer: 0
explain: |
  В grid то же даёт `place-items: center`.
```

```quiz
id: test-fr
type: choice
part: "Flexbox, Grid и адаптивность"
prompt: "Что означает grid-template-columns: 1fr 2fr?"
options:
  - "Две колонки, свободное место делится между ними 1 : 2"
  - "Две колонки по 1 и 2 пикселя"
  - "Одна колонка шириной в 3 доли"
  - "Колонки по 1 и 2 rem"
answer: 0
explain: |
  `fr` — доля свободного пространства контейнера.
```

```quiz
id: test-mobile-first
type: choice
part: "Flexbox, Grid и адаптивность"
prompt: Что такое подход mobile first в CSS?
options:
  - "Базовые стили пишут для узкого экрана, а медиазапросы min-width добавляют раскладку для широких"
  - "Сначала делают мобильное приложение, потом сайт"
  - "Сайт показывают только на телефонах"
  - "Медиазапросы max-width для каждого телефона"
answer: 0
explain: |
  Простая одноколоночная раскладка — основа, сложность добавляется по мере роста экрана.
```

```quiz
id: test-bem
type: choice
part: "Flexbox, Grid и адаптивность"
level: middle
prompt: Какую проблему решает соглашение БЭМ (block__element--modifier)?
options:
  - "Конфликты и рост специфичности глобальных стилей: у каждого элемента свой класс одного уровня"
  - "Ускоряет загрузку CSS"
  - "Заменяет медиазапросы"
  - "Добавляет переменные в CSS"
answer: 0
explain: |
  Все селекторы — один класс, поэтому порядок и специфичность предсказуемы.
```

```quiz
id: test-where
type: choice
part: "Flexbox, Grid и адаптивность"
level: middle
prompt: Какая специфичность у селектора :where(#main .card) p?
options:
  - "(0, 0, 1): :where() не добавляет специфичности"
  - "(1, 1, 1)"
  - "(1, 1, 0)"
  - "(0, 1, 1)"
answer: 0
explain: |
  `:where()` удобен для базовых стилей, которые легко перебить.
```

::::
