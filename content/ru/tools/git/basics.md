---
id: tools.git.basics
title: Git изнутри
level: junior
tracks: [backend, fullstack, frontend]
minutes: 45
order: 1
requires: [arch.distributed.observability]
quickCheck: [three-areas, branch-is-pointer, reset-vs-revert, detached-head]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-copy-folders
type: choice
prompt: Разработчик хранит версии проекта папками project_v1, project_v2_final, project_v2_final_fixed. Что ему даст система контроля версий?
options:
  - "Историю всех изменений с авторами и описаниями, параллельную работу в ветках и слияние чужих правок"
  - "Только резервную копию"
  - "Автоматическое исправление ошибок"
  - "Ускорение компиляции"
answer: 0
explain: |
  Git хранит каждое состояние проекта как коммит, позволяет вернуться к любому, сравнить их и работать над несколькими задачами параллельно.
```

::::

::::part Коммиты и три области

### Что хранит Git

**Git** — распределённая система контроля версий. «Распределённая» значит, что у каждого разработчика на компьютере **полная копия** репозитория со всей историей. Коммитить, смотреть историю, создавать ветки можно без сети; с сервером (GitHub, GitLab) обмениваются только при `push` и `fetch`.

**Коммит** — снимок всего проекта в момент фиксации (не разница, а полное состояние, хотя одинаковые файлы хранятся один раз). У коммита есть:

- **хеш** — уникальный идентификатор (SHA-1 из 40 шестнадцатеричных символов, обычно показывают первые 7: `a5d2efe`);
- автор, дата, сообщение;
- ссылка на **родителя** — предыдущий коммит (у коммита слияния родителей два).

Хеш вычисляется из содержимого коммита, включая хеш родителя. Поэтому изменить старый коммит, не изменив хеши всех последующих, невозможно: история защищена от незаметной подмены.

### Три области

Файл проходит три места:

| Область | Что это | Как попасть |
|---|---|---|
| Рабочая папка | файлы, которые вы редактируете | правка в редакторе |
| Индекс (staging area) | то, что войдёт в следующий коммит | `git add` |
| Репозиторий | зафиксированная история | `git commit` |

```shell
git status                  # что изменено и что в индексе
git add Program.cs          # положить изменения файла в индекс
git add -p                  # выбрать изменения по кускам
git commit -m "fix: handle empty cart"
git diff                    # рабочая папка против индекса
git diff --staged           # индекс против последнего коммита
```

Индекс позволяет собрать в коммит **часть** изменений: поправили баг и заодно переименовали переменную — это два коммита, а не один.

### Хорошие коммиты

- Один коммит — одно логическое изменение, после которого проект собирается.
- Сообщение объясняет **что и зачем**: `fix: return 404 for deleted orders`, а не `fix` или `changes`.
- Часто используют **Conventional Commits**: `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:` — по ним генерируют журнал изменений и номер версии.

### .gitignore

Файл `.gitignore` перечисляет, что не должно попадать в репозиторий: результаты сборки (`bin/`, `obj/`), настройки IDE (`.vs/`, `.idea/`), зависимости (`node_modules/`), секреты (`.env`, `appsettings.Development.json` с паролями). Если файл уже закоммичен, `.gitignore` его не уберёт — нужно `git rm --cached <файл>`.

Закоммиченный пароль остаётся в истории даже после удаления файла. Его считают скомпрометированным и меняют.

```quiz
id: three-areas
type: choice
prompt: Вы изменили два файла и выполнили git add только для одного, затем git commit. Что попадёт в коммит?
options:
  - "Только изменения файла, добавленного в индекс"
  - "Оба файла"
  - "Ничего, нужен git push"
  - "Все файлы проекта заново"
answer: 0
explain: |
  Коммит фиксирует содержимое индекса. Второй файл остаётся изменённым в рабочей папке.
variants:
  - prompt: Какая команда показывает изменения, которые уже добавлены в индекс, но ещё не закоммичены?
    options:
      - "git diff --staged"
      - "git diff"
      - "git log"
      - "git status -v -v -v"
    explain: |
      Просто `git diff` сравнивает рабочую папку с индексом, то есть показывает ещё не добавленное.
```

```quiz
id: commit-hash
type: choice
prompt: Почему нельзя незаметно изменить коммит в середине истории?
options:
  - "Хеш коммита зависит от содержимого и хеша родителя, поэтому изменятся хеши всех последующих коммитов"
  - "Git запрещает редактировать файлы"
  - "Старые коммиты хранятся только на сервере"
  - "Коммиты зашифрованы паролем"
answer: 0
explain: |
  Любая правка порождает новую цепочку коммитов, и это видно всем, у кого есть старая.
```

::::

::::part Ветки и HEAD

### Ветка — это указатель

**Ветка** в Git — не копия файлов, а просто **подвижная ссылка на коммит**: файл с хешем внутри. Создать ветку — записать 40 символов, поэтому ветки в Git дешёвые и их создают на каждую задачу.

Когда вы коммитите в ветку, она передвигается на новый коммит.

**HEAD** — указатель на то, где вы сейчас. Обычно он указывает на ветку (`HEAD → main → a5d2efe`), и новый коммит двигает эту ветку.

```shell
git branch feature/cart       # создать ветку на текущем коммите
git switch feature/cart       # перейти на неё (старый вариант: git checkout)
git switch -c feature/cart    # создать и перейти одной командой
git branch                    # список веток
git log --oneline --graph --all
```

### Detached HEAD

Если перейти не на ветку, а на конкретный коммит (`git switch --detach a5d2efe` или `git checkout a5d2efe`), HEAD указывает прямо на коммит — **отсоединённый HEAD**. Смотреть код можно, но новые коммиты не принадлежат никакой ветке: после перехода на другую ветку на них ничего не указывает, и их будет трудно найти. Чтобы сохранить работу — создать ветку: `git switch -c fix/from-old-version`.

Потерянные коммиты ещё можно найти через **reflog** — журнал перемещений HEAD: `git reflog` покажет хеши, а `git branch rescue <хеш>` вернёт их в ветку. Reflog хранится локально и ограниченное время.

### Удалённые репозитории

**Remote** — ссылка на копию репозитория на сервере, обычно `origin`.

```shell
git clone https://github.com/user/app.git
git fetch origin              # скачать новые коммиты, ничего не меняя в своих ветках
git pull                      # fetch + слияние в текущую ветку
git push -u origin feature/cart   # отправить ветку и запомнить связь
```

`origin/main` — **ветка удалённого отслеживания**: ваша локальная запись о том, где была `main` на сервере при последнем `fetch`. Она не обновляется сама — только при `fetch`/`pull`.

```quiz
id: branch-is-pointer
type: choice
prompt: Что физически создаёт команда git branch feature/x?
options:
  - "Новый указатель на текущий коммит — файл с хешем"
  - "Полную копию всех файлов проекта"
  - "Новый репозиторий"
  - "Новый коммит"
answer: 0
explain: |
  Поэтому ветки в Git создаются мгновенно, и их не жалко делать на каждую задачу.
variants:
  - prompt: Что такое HEAD в Git?
    options:
      - "Указатель на текущее положение: обычно на ветку, а через неё на коммит"
      - "Самый первый коммит репозитория"
      - "Главная ветка на сервере"
      - "Последний коммит на GitHub"
    explain: |
      Новый коммит становится дочерним для того, на что указывает HEAD, и ветка передвигается на него.
```

```quiz
id: detached-head
type: choice
prompt: Вы перешли на старый коммит по хешу, сделали два коммита и переключились на main. Что с этими коммитами?
options:
  - "На них не указывает ни одна ветка; найти их можно через git reflog и сохранить в новую ветку"
  - "Они автоматически попали в main"
  - "Они удалены немедленно"
  - "Они отправлены на сервер"
answer: 0
explain: |
  Это работа в отсоединённом HEAD. Перед уходом стоило создать ветку: `git switch -c <имя>`.
variants:
  - prompt: Чем git fetch отличается от git pull?
    options:
      - "fetch только скачивает новые коммиты и обновляет origin/*, pull ещё и вливает их в текущую ветку"
      - "Это синонимы"
      - "fetch отправляет коммиты на сервер"
      - "pull только скачивает, не меняя ветку"
    explain: |
      `fetch` безопасен: после него можно посмотреть, что пришло, и только потом сливать.
```

::::

::::part Отмена изменений

### Отменить незакоммиченное

```shell
git restore Program.cs            # вернуть файл к состоянию индекса (потерять правки)
git restore --staged Program.cs   # убрать из индекса, правки остаются в файле
git stash                         # спрятать все правки, чтобы переключиться на другую задачу
git stash pop                     # вернуть спрятанное
```

### Исправить последний коммит

`git commit --amend` заменяет последний коммит новым (с другим хешем): поправить сообщение или добавить забытый файл. Только для коммитов, которые ещё **не отправлены** — иначе история у вас и на сервере разойдётся.

### reset и revert

**`git reset`** передвигает текущую ветку на другой коммит — переписывает историю:

| Режим | Ветка | Индекс | Рабочая папка |
|---|---|---|---|
| `--soft` | передвинута | не тронут | не тронута |
| `--mixed` (по умолчанию) | передвинута | сброшен | не тронута |
| `--hard` | передвинута | сброшен | сброшена — правки потеряны |

`git reset --soft HEAD~1` — «раскоммитить» последний коммит, оставив изменения в индексе. `HEAD~1` — родитель текущего коммита, `HEAD~3` — три шага назад.

**`git revert <хеш>`** создаёт **новый** коммит, отменяющий изменения указанного. История не переписывается.

Правило: в **общих** ветках (main, ветки, которые уже видели другие) — только `revert`. `reset` и `amend` — для локальных, ещё не отправленных коммитов. Если всё же переписали отправленную ветку и нужно её перезаписать на сервере — `git push --force-with-lease`: в отличие от `--force`, он откажет, если на сервере появились чужие коммиты, которых вы не видели.

:::level middle

### Как Git хранит данные

Внутри `.git/objects` четыре типа объектов, адресуемых хешем содержимого:

- **blob** — содержимое файла (без имени);
- **tree** — каталог: список имён, прав и хешей blob-ов и вложенных tree;
- **commit** — хеш корневого tree, хеши родителей, автор, сообщение;
- **tag** — аннотированная метка.

Одинаковое содержимое — один и тот же blob, сколько бы раз и где бы файл ни встречался. Поэтому снимок проекта при каждом коммите почти ничего не стоит: новые объекты появляются только для изменённых файлов. Периодически Git упаковывает объекты в pack-файлы с дельта-сжатием.

Ветки — файлы в `.git/refs/heads/`, HEAD — файл `.git/HEAD` с текстом `ref: refs/heads/main`.

### git bisect

Баг появился «где-то за последние 200 коммитов». `git bisect` — двоичный поиск по истории: отмечаете хороший и плохой коммит, Git переключает на середину, вы отвечаете `good` или `bad`. Виновный коммит находится примерно за log₂(200) ≈ 8 шагов. Можно автоматизировать: `git bisect run dotnet test`.

```quiz
id: blob-dedup
type: choice
prompt: В проекте 1000 файлов, вы изменили один и закоммитили. Сколько новых blob-объектов появится?
options:
  - "Один — для изменённого файла; остальные ссылаются на уже существующие blob-ы"
  - "Тысяча — полный снимок"
  - "Ни одного, Git хранит только разницу"
  - "Две тысячи"
answer: 0
explain: |
  Объекты адресуются хешем содержимого, неизменённые файлы дают те же хеши. Новыми будут ещё tree на пути к файлу и сам коммит.
```

:::

```quiz
id: reset-vs-revert
type: choice
prompt: Коммит с ошибкой уже в main на сервере, и коллеги его забрали. Как правильно отменить его?
options:
  - "git revert <хеш> — новый коммит, отменяющий изменения, без переписывания истории"
  - "git reset --hard HEAD~1 и git push --force"
  - "Удалить репозиторий и создать заново"
  - "git commit --amend"
answer: 0
explain: |
  Переписывание общей ветки ломает историю у всех, кто уже её забрал.
variants:
  - prompt: Что делает git reset --soft HEAD~1?
    options:
      - "Передвигает ветку на родителя, а изменения последнего коммита остаются в индексе"
      - "Удаляет изменения последнего коммита безвозвратно"
      - "Создаёт отменяющий коммит"
      - "Отправляет коммит на сервер"
    explain: |
      Удобно, чтобы переделать последний локальный коммит. `--hard` выбросил бы изменения.
```

```quiz
id: force-with-lease
type: choice
prompt: Чем git push --force-with-lease безопаснее git push --force?
options:
  - "Он откажет, если на сервере появились коммиты, которых нет в вашей копии origin/ветки, и не затрёт чужую работу"
  - "Он не переписывает историю"
  - "Он делает резервную копию на сервере"
  - "Ничем"
answer: 0
explain: |
  `--force` перезапишет ветку на сервере в любом случае, даже если коллега только что туда запушил.
```

::::

::::practice

```quiz
id: mini-git-task
type: code
lang: csharp
prompt: |
  Допишите `MiniRepo` — модель веток и коммитов Git. Коммит: `Commit(string Id, string Message, string? Parent)`; id — `"c1"`, `"c2"`… по порядку создания. Репозиторий создаётся с веткой `main` без коммитов, HEAD на `main`. `Commit(message)` создаёт коммит, родитель — текущий коммит HEAD (или `null`), и передвигает текущую ветку (в отсоединённом HEAD — только сам HEAD). `Branch(name)` создаёт ветку на текущем коммите (существующее имя — `InvalidOperationException`). `Switch(name)` переходит на ветку; `Detach(id)` — на коммит. `Log()` — сообщения от текущего коммита к корню по родителям. `CurrentBranch` — имя ветки или `null` в отсоединённом HEAD. `Head` — id текущего коммита или `null`.
starter: |
  public record Commit(string Id, string Message, string? Parent);

  public class MiniRepo
  {
      public string? CurrentBranch => throw new NotImplementedException();
      public string? Head => throw new NotImplementedException();

      public string Commit(string message)
      {
      }

      public void Branch(string name)
      {
      }

      public void Switch(string name)
      {
      }

      public void Detach(string commitId)
      {
      }

      public List<string> Log()
      {
      }
  }
tests: |
  var repo = new MiniRepo();
  Assert.Null(repo.Head);
  repo.Commit("init");
  repo.Commit("add cart");
  repo.Branch("feature");
  repo.Switch("feature");
  var c3 = repo.Commit("discount");
  Assert.Equal("c3", c3);
  Assert.Equal(new List<string> { "discount", "add cart", "init" }, repo.Log());

  repo.Switch("main");
  Assert.Equal("c2", repo.Head);
  repo.Commit("fix typo");
  Assert.Equal(new List<string> { "fix typo", "add cart", "init" }, repo.Log());
  Assert.Throws<InvalidOperationException>(() => repo.Branch("feature"));

  repo.Detach("c1");
  Assert.Null(repo.CurrentBranch);
  repo.Commit("experiment");
  Assert.Equal(new List<string> { "experiment", "init" }, repo.Log());
  repo.Switch("main");
  Assert.Equal("main", repo.CurrentBranch);
  Assert.Equal("c4", repo.Head);
solution: |
  public record Commit(string Id, string Message, string? Parent);

  public class MiniRepo
  {
      private readonly Dictionary<string, Commit> _commits = new();
      private readonly Dictionary<string, string?> _branches = new() { ["main"] = null };
      private string? _branch = "main";
      private string? _detached;

      public string? CurrentBranch => _branch;
      public string? Head => _branch is null ? _detached : _branches[_branch];

      public string Commit(string message)
      {
          var id = "c" + (_commits.Count + 1);
          _commits[id] = new Commit(id, message, Head);
          if (_branch is null) _detached = id;
          else _branches[_branch] = id;
          return id;
      }

      public void Branch(string name)
      {
          if (_branches.ContainsKey(name)) throw new InvalidOperationException($"Branch {name} exists");
          _branches[name] = Head;
      }

      public void Switch(string name)
      {
          if (!_branches.ContainsKey(name)) throw new InvalidOperationException($"No branch {name}");
          _branch = name;
          _detached = null;
      }

      public void Detach(string commitId)
      {
          _branch = null;
          _detached = commitId;
      }

      public List<string> Log()
      {
          var result = new List<string>();
          for (var id = Head; id is not null; id = _commits[id].Parent)
              result.Add(_commits[id].Message);
          return result;
      }
  }
explain: |
  Ветка — это просто запись «имя → id коммита», а коммит знает только своего родителя. История ветки — это путь по родителям от её коммита. Коммит `experiment` существует, но после `Switch("main")` на него не указывает ни одна ветка: в настоящем Git его нашёл бы только reflog.
variants:
  - prompt: |
      Допишите `GitIgnore` — упрощённое сопоставление путей с правилами `.gitignore`. Правила — строки; пустые и начинающиеся с `#` пропускаются. `*` — любые символы, кроме `/`; `**` — любые символы, включая `/`; `?` — один символ, кроме `/`. Правило, оканчивающееся на `/`, относится к каталогу: путь игнорируется, если любой его каталог совпадает с правилом. Правило без `/` в середине сравнивается с **любым** сегментом пути; с `/` (или начинающееся с `/`) — с путём от корня. Правило с `!` в начале отменяет игнорирование; побеждает последнее подходящее правило. Пути — относительные, через `/`.
    starter: |
      public class GitIgnore
      {
          public GitIgnore(string content)
          {
          }

          public bool IsIgnored(string path)
          {
          }
      }
    tests: |
      var ignore = new GitIgnore("""
          # build output
          bin/
          obj/
          *.user

          /secrets.json
          logs/**/*.log
          *.log
          !keep.log
          """);

      Assert.True(ignore.IsIgnored("bin/Debug/app.dll"));
      Assert.True(ignore.IsIgnored("src/Api/obj/project.assets.json"));
      Assert.True(ignore.IsIgnored("App.csproj.user"));
      Assert.True(ignore.IsIgnored("secrets.json"));
      Assert.False(ignore.IsIgnored("src/secrets.json"));
      Assert.True(ignore.IsIgnored("logs/2026/12/app.log"));
      Assert.True(ignore.IsIgnored("src/debug.log"));
      Assert.False(ignore.IsIgnored("keep.log"));
      Assert.False(ignore.IsIgnored("src/Program.cs"));
      Assert.False(ignore.IsIgnored("binary.txt"));
    solution: |
      public class GitIgnore
      {
          private readonly List<(bool Negate, bool DirOnly, bool Anchored, string Pattern)> _rules = new();

          public GitIgnore(string content)
          {
              foreach (var raw in content.Split('\n'))
              {
                  var line = raw.Trim();
                  if (line.Length == 0 || line.StartsWith('#')) continue;
                  var negate = line.StartsWith('!');
                  if (negate) line = line[1..];
                  var dirOnly = line.EndsWith('/');
                  if (dirOnly) line = line.TrimEnd('/');
                  var anchored = line.Contains('/');
                  _rules.Add((negate, dirOnly, anchored, line.TrimStart('/')));
              }
          }

          public bool IsIgnored(string path)
          {
              var segments = path.Split('/');
              bool ignored = false;
              foreach (var rule in _rules)
              {
                  if (Matches(rule, segments)) ignored = !rule.Negate;
              }
              return ignored;
          }

          private static bool Matches((bool Negate, bool DirOnly, bool Anchored, string Pattern) rule, string[] segments)
          {
              int last = rule.DirOnly ? segments.Length - 1 : segments.Length;
              if (rule.Anchored)
              {
                  for (int n = 1; n <= last; n++)
                      if (Glob(rule.Pattern, string.Join('/', segments.Take(n)))) return true;
                  return false;
              }
              for (int i = 0; i < last; i++)
                  if (Glob(rule.Pattern, segments[i])) return true;
              return false;
          }

          private static bool Glob(string pattern, string text) => Match(pattern, 0, text, 0);

          private static bool Match(string p, int i, string t, int j)
          {
              if (i == p.Length) return j == t.Length;
              if (p[i] == '*')
              {
                  bool deep = i + 1 < p.Length && p[i + 1] == '*';
                  int next = deep ? i + 2 : i + 1;
                  if (deep && next < p.Length && p[next] == '/') next++;
                  for (int k = j; k <= t.Length; k++)
                  {
                      if (Match(p, next, t, k)) return true;
                      if (k < t.Length && t[k] == '/' && !deep) return false;
                  }
                  return false;
              }
              if (j == t.Length) return false;
              if (p[i] == '?') return t[j] != '/' && Match(p, i + 1, t, j + 1);
              return p[i] == t[j] && Match(p, i + 1, t, j + 1);
          }
      }
    explain: |
      Порядок правил важен: `!keep.log` стоит после `*.log` и поэтому побеждает. Правило `/secrets.json` привязано к корню, а `bin/` без привязки ловит каталог `bin` на любой глубине. Проверить, какое правило сработало в настоящем репозитории, можно командой `git check-ignore -v <путь>`.
```

```quiz
id: reset-task
type: code
lang: csharp
prompt: |
  Допишите `ResetModel` — три режима `git reset`. Состояние — три словаря «файл → содержимое»: `Commits` (снимки по id), `Index` и `WorkTree`, а также `Head` — id текущего коммита. `Reset(target, mode)`: `"soft"` — только `Head = target`; `"mixed"` — ещё и индекс становится копией снимка `target`; `"hard"` — индекс и рабочая папка становятся копиями снимка. Неизвестный режим или коммит — `ArgumentException`. `Status()` — строки по файлам, отсортированным по имени (Ordinal): `"staged <файл>"`, если в индексе не то, что в снимке HEAD (включая новые и удалённые файлы); `"modified <файл>"`, если в рабочей папке не то, что в индексе. У файла могут быть обе строки, сначала staged.
starter: |
  public class ResetModel
  {
      public Dictionary<string, Dictionary<string, string>> Commits { get; } = new();
      public Dictionary<string, string> Index { get; set; } = new();
      public Dictionary<string, string> WorkTree { get; set; } = new();
      public string Head { get; set; } = "";

      public void Reset(string target, string mode)
      {
      }

      public List<string> Status()
      {
      }
  }
tests: |
  var m = new ResetModel();
  m.Commits["c1"] = new() { ["a.cs"] = "v1" };
  m.Commits["c2"] = new() { ["a.cs"] = "v2", ["b.cs"] = "new" };
  m.Head = "c2";
  m.Index = new(m.Commits["c2"]);
  m.WorkTree = new(m.Commits["c2"]) { ["a.cs"] = "v3" };
  Assert.Equal(new List<string> { "modified a.cs" }, m.Status());

  m.Reset("c1", "soft");
  Assert.Equal(new List<string> { "staged a.cs", "modified a.cs", "staged b.cs" }, m.Status());

  m.Reset("c1", "mixed");
  Assert.Equal(new List<string> { "modified a.cs", "modified b.cs" }, m.Status());
  Assert.Equal("v3", m.WorkTree["a.cs"]);

  m.Reset("c1", "hard");
  Assert.Equal(new List<string>(), m.Status());
  Assert.Equal("v1", m.WorkTree["a.cs"]);
  Assert.False(m.WorkTree.ContainsKey("b.cs"));

  m.Index["a.cs"] = "x";
  m.Commits["c1"]["a.cs"] = "v1";
  Assert.Equal("v1", m.WorkTree["a.cs"]);
  Assert.Throws<ArgumentException>(() => m.Reset("c9", "hard"));
  Assert.Throws<ArgumentException>(() => m.Reset("c1", "medium"));
solution: |
  public class ResetModel
  {
      public Dictionary<string, Dictionary<string, string>> Commits { get; } = new();
      public Dictionary<string, string> Index { get; set; } = new();
      public Dictionary<string, string> WorkTree { get; set; } = new();
      public string Head { get; set; } = "";

      public void Reset(string target, string mode)
      {
          if (!Commits.TryGetValue(target, out var snapshot)) throw new ArgumentException($"Unknown commit {target}");
          if (mode is not ("soft" or "mixed" or "hard")) throw new ArgumentException($"Unknown mode {mode}");

          Head = target;
          if (mode is "mixed" or "hard") Index = new Dictionary<string, string>(snapshot);
          if (mode is "hard") WorkTree = new Dictionary<string, string>(snapshot);
      }

      private static IEnumerable<string> Changed(Dictionary<string, string> a, Dictionary<string, string> b) =>
          a.Keys.Union(b.Keys).Where(f => a.GetValueOrDefault(f) != b.GetValueOrDefault(f));

      public List<string> Status()
      {
          var staged = Changed(Commits[Head], Index).ToHashSet();
          var modified = Changed(Index, WorkTree).ToHashSet();
          var result = new List<string>();
          foreach (var file in staged.Union(modified).OrderBy(f => f, StringComparer.Ordinal))
          {
              if (staged.Contains(file)) result.Add("staged " + file);
              if (modified.Contains(file)) result.Add("modified " + file);
          }
          return result;
      }
  }
explain: |
  После `soft` изменения коммита c2 оказались в индексе («staged»): так «раскоммичивают», чтобы переделать коммит. После `mixed` они спустились в рабочую папку. `hard` выбросил всё, включая незакоммиченную правку `v3`, — поэтому с ним осторожно. Копии словарей нужны, чтобы изменение индекса не испортило снимок коммита.
variants:
  - prompt: |
      Допишите `Bisect` — двоичный поиск коммита, где появилась ошибка, как `git bisect`. Коммиты — список id от старого к новому. Известно, что первый коммит хороший, а последний плохой, и после первого плохого все следующие тоже плохие. `Find(commits, isBad)` возвращает `(FirstBad, Steps)`: id первого плохого коммита и сколько раз вызывался `isBad`. Проверять крайние коммиты не нужно. Меньше двух коммитов — `ArgumentException`. Число проверок не больше ⌈log₂(n)⌉.
    starter: |
      public static class Bisect
      {
          public static (string FirstBad, int Steps) Find(List<string> commits, Func<string, bool> isBad)
          {
          }
      }
    tests: |
      var commits = Enumerable.Range(1, 200).Select(i => "c" + i).ToList();
      var (bad, steps) = Bisect.Find(commits, c => int.Parse(c[1..]) >= 137);
      Assert.Equal("c137", bad);
      Assert.True(steps <= 8);

      Assert.Equal("c2", Bisect.Find(new List<string> { "c1", "c2" }, _ => throw new InvalidOperationException()).FirstBad);
      Assert.Equal("c2", Bisect.Find(commits, c => c != "c1").FirstBad);
      Assert.Equal("c200", Bisect.Find(commits, c => c == "c200").FirstBad);
      Assert.Throws<ArgumentException>(() => Bisect.Find(new List<string> { "c1" }, _ => true));
    solution: |
      public static class Bisect
      {
          public static (string FirstBad, int Steps) Find(List<string> commits, Func<string, bool> isBad)
          {
              if (commits.Count < 2) throw new ArgumentException("Need a good and a bad commit");
              int good = 0, bad = commits.Count - 1, steps = 0;
              while (bad - good > 1)
              {
                  int mid = good + (bad - good) / 2;
                  steps++;
                  if (isBad(commits[mid])) bad = mid;
                  else good = mid;
              }
              return (commits[bad], steps);
          }
      }
    explain: |
      Инвариант: `good` всегда хороший, `bad` всегда плохой, и между ними сужается интервал. 200 коммитов проверяются за 8 шагов вместо 200. В настоящем Git `git bisect run dotnet test` делает это сам, запуская тесты на каждом шаге.
```

::::

::::traps

- **Коммит фиксирует индекс**, а не все изменения в папке.
- **Ветка — указатель, HEAD — указатель на указатель.**
- **Коммиты в отсоединённом HEAD теряются**, если не создать ветку (спасает reflog).
- **`origin/main` обновляется только при fetch/pull.**
- **`reset --hard` уничтожает незакоммиченные правки.**
- **Общую историю не переписывают**: `revert`, а не `reset` + `--force`.
- **`--force-with-lease` вместо `--force`.**
- **`.gitignore` не убирает уже закоммиченные файлы**, а пароль из истории считается утёкшим.

::::

::::summary

```quiz
id: git-basics-recall
type: recall
prompt: Как устроен Git и как отменять изменения?
answer: |
  **Основа:** распределённая система, полная копия у каждого. Коммит — снимок с хешем, автором, сообщением и родителем(ями); хеш зависит от родителя — история неизменяема.
  **Три области:** рабочая папка → `git add` → индекс → `git commit` → репозиторий; `git diff` / `--staged`; `add -p`. Хорошие коммиты, Conventional Commits, `.gitignore` (`git rm --cached`).
  **Ветки:** подвижный указатель на коммит; HEAD — где мы; `switch -c`; detached HEAD и reflog; remote `origin`, `fetch` vs `pull`, `origin/main` — локальная запись.
  **Отмена:** `restore`, `restore --staged`, `stash`, `commit --amend` (только локально); `reset --soft/--mixed/--hard`; `revert` — новый отменяющий коммит для общих веток; `push --force-with-lease`.
  **Middle:** объекты blob/tree/commit/tag, адресация по содержимому, дедупликация; `git bisect`.
```

::::

::::test

```quiz
id: test-distributed
type: choice
part: "Коммиты и три области"
prompt: Что значит, что Git — распределённая система контроля версий?
options:
  - "У каждого разработчика полная копия репозитория со всей историей, и большинство операций идут без сервера"
  - "Файлы проекта хранятся на разных серверах по частям"
  - "Коммит возможен только при подключении к серверу"
  - "Git работает только в облаке"
answer: 0
explain: |
  С сервером синхронизируются при push и fetch.
```

```quiz
id: test-parent
type: choice
part: "Коммиты и три области"
prompt: Сколько родителей у коммита слияния двух веток?
options:
  - "Два"
  - "Ни одного"
  - "Один"
  - "Столько, сколько файлов изменено"
answer: 0
explain: |
  У обычного коммита один родитель, у самого первого — ни одного.
```

```quiz
id: test-gitignore-committed
type: choice
part: "Коммиты и три области"
prompt: Файл appsettings.Local.json уже закоммичен. Вы добавили его в .gitignore. Что изменится?
options:
  - "Ничего: Git продолжит отслеживать файл, пока его не убрать командой git rm --cached"
  - "Файл удалится из истории"
  - "Файл удалится с диска"
  - "Git перестанет отслеживать файл"
answer: 0
explain: |
  `.gitignore` влияет только на неотслеживаемые файлы. Из прошлых коммитов файл никуда не денется.
```

```quiz
id: test-commit-message
type: choice
part: "Коммиты и три области"
prompt: Какое сообщение коммита лучше?
options:
  - "fix: return 404 when the order is deleted"
  - "fix"
  - "changes"
  - "asdf"
answer: 0
explain: |
  Сообщение должно объяснять, что и зачем изменено, чтобы через полгода его понял любой.
```

```quiz
id: test-switch-c
type: choice
part: "Ветки и HEAD"
prompt: Какая команда создаёт ветку feature/login и сразу переходит на неё?
options:
  - "git switch -c feature/login"
  - "git branch -m feature/login"
  - "git commit -b feature/login"
  - "git push feature/login"
answer: 0
explain: |
  Старый эквивалент — `git checkout -b feature/login`.
```

```quiz
id: test-origin-stale
type: choice
part: "Ветки и HEAD"
prompt: Коллега запушил коммит в main час назад. Вы не делали fetch. Что показывает у вас origin/main?
options:
  - "Старое положение — каким оно было при вашем последнем fetch"
  - "Новый коммит коллеги"
  - "Ничего, ветка пуста"
  - "Ошибку"
answer: 0
explain: |
  Ветки удалённого отслеживания обновляются только при обмене с сервером.
```

```quiz
id: test-reflog
type: choice
part: "Ветки и HEAD"
prompt: Вы случайно сделали git reset --hard и потеряли два коммита. Как их найти?
options:
  - "git reflog покажет прежние положения HEAD с хешами, по ним можно создать ветку"
  - "Никак, они удалены навсегда"
  - "git log --all"
  - "Только из резервной копии"
answer: 0
explain: |
  Коммиты остаются в репозитории ещё какое-то время, просто на них не указывает ни одна ветка.
```

```quiz
id: test-detached-save
type: choice
part: "Ветки и HEAD"
prompt: Вы в отсоединённом HEAD сделали полезный коммит. Как его сохранить?
options:
  - "Создать ветку на текущем коммите: git switch -c <имя>"
  - "Выполнить git push без аргументов"
  - "Ничего делать не нужно"
  - "git stash"
answer: 0
explain: |
  Ветка будет указывать на коммит, и он не потеряется после перехода на другую ветку.
```

```quiz
id: test-restore-staged
type: choice
part: "Отмена изменений"
prompt: Что делает git restore --staged Program.cs?
options:
  - "Убирает изменения файла из индекса, оставляя их в рабочей папке"
  - "Удаляет файл"
  - "Отменяет изменения в рабочей папке"
  - "Создаёт коммит"
answer: 0
explain: |
  Без `--staged` команда вернула бы сам файл к состоянию индекса, и правки потерялись бы.
```

```quiz
id: test-amend-pushed
type: choice
part: "Отмена изменений"
prompt: Почему нельзя делать git commit --amend для коммита, уже отправленного в общую ветку?
options:
  - "amend создаёт новый коммит с другим хешем, и ваша история разойдётся с историей коллег"
  - "amend не работает после push"
  - "amend удаляет ветку"
  - "Можно, это безопасно"
answer: 0
explain: |
  Коллегам придётся разбираться с расхождением. В общих ветках исправляют новым коммитом.
```

```quiz
id: test-stash
type: choice
part: "Отмена изменений"
prompt: Вы на середине задачи, а нужно срочно переключиться на исправление бага в другой ветке. Изменения ещё не готовы к коммиту. Что сделать?
options:
  - "git stash, переключиться, потом вернуться и git stash pop"
  - "git reset --hard"
  - "Удалить изменённые файлы"
  - "Скопировать проект в другую папку"
answer: 0
explain: |
  Stash временно прячет незакоммиченные правки и возвращает их позже.
```

```quiz
id: test-head-tilde
type: choice
part: "Отмена изменений"
prompt: На какой коммит указывает HEAD~2?
options:
  - "На «деда» текущего коммита — два шага назад по первым родителям"
  - "На второй коммит в истории репозитория"
  - "На ветку номер 2"
  - "На коммит, который будет через два"
answer: 0
explain: |
  `HEAD~1` — родитель, `HEAD~2` — родитель родителя.
```

```quiz
id: test-tree-object
type: choice
part: "Отмена изменений"
level: middle
prompt: Что хранит объект tree в Git?
options:
  - "Список имён файлов и подкаталогов с правами и хешами их blob- и tree-объектов"
  - "Содержимое файла"
  - "Сообщение коммита"
  - "Список веток"
answer: 0
explain: |
  Blob хранит только содержимое без имени, имена живут в tree.
```

```quiz
id: test-bisect
type: choice
part: "Отмена изменений"
level: middle
prompt: Сколько примерно шагов понадобится git bisect, чтобы найти виновный коммит среди 1000?
options:
  - "Около 10"
  - "Около 500"
  - "1000"
  - "Около 100"
answer: 0
explain: |
  Двоичный поиск: log₂(1000) ≈ 10.
```

::::
