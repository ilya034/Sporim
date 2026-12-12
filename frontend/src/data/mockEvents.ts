import type { EventDetails } from '../types'

export const mockEvents: EventDetails[] = [
  {
    id: '4b6b9157-878f-4b67-b09f-eab7abf0c001',
    slug: 'spirit-vs-falcons-major-final',
    category: 'esports',
    title: 'Победит ли Team Spirit в финале Major?',
    descriptionSnippet:
      'Финальный матч международного турнира. Серия пройдёт в формате best of 5',
    description:
      'Team Spirit встретится с Team Falcons в финале международного турнира. Победителем станет команда, которая первой выиграет три карты',
    resolutionRules:
      'Исход «Да» фиксируется, если Team Spirit побеждает в серии. Учитывается официальный результат организатора турнира',
    status: 'awaiting_result',
    eventDate: '2026-12-02T16:00:00Z',
    acceptUntil: '2026-12-02T15:30:00Z',
    participantsCount: 2847,
    outcomes: [
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5161001',
        code: 'YES',
        title: 'Да, Team Spirit победит',
        sortOrder: 1,
        consensusPercent: 62,
      },
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5161002',
        code: 'NO',
        title: 'Нет, победит Team Falcons',
        sortOrder: 2,
        consensusPercent: 38,
      },
    ],
    myPrediction: null,
    resolution: null,
  },
  {
    id: '4b6b9157-878f-4b67-b09f-eab7abf0c002',
    slug: 'gta-vi-trailer-2026',
    category: 'pop_culture',
    title: 'Выйдет ли новый трейлер GTA VI до конца 2026 года?',
    descriptionSnippet:
      'Официальный ролик Rockstar Games длительностью от одной минуты',
    description:
      'Прогноз касается выхода нового официального трейлера GTA VI на ресурсах Rockstar Games до конца 2026 года',
    resolutionRules:
      'Исход «Да» фиксируется, если до 31 декабря 2026 года включительно Rockstar Games публикует новый официальный трейлер длительностью не менее одной минуты',
    status: 'open',
    eventDate: '2026-12-31T20:59:59Z',
    acceptUntil: '2026-12-20T20:59:59Z',
    participantsCount: 5194,
    outcomes: [
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5162001',
        code: 'YES',
        title: 'Да, трейлер выйдет',
        sortOrder: 1,
        consensusPercent: 71,
      },
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5162002',
        code: 'NO',
        title: 'Нет, трейлера не будет',
        sortOrder: 2,
        consensusPercent: 29,
      },
    ],
    myPrediction: null,
    resolution: null,
  },
  {
    id: '4b6b9157-878f-4b67-b09f-eab7abf0c003',
    slug: 'central-bank-rate-december',
    category: 'macro',
    title: 'Опустит ли ЦБ ключевую ставку ниже 15%?',
    descriptionSnippet:
      'Решение Банка России на последнем заседании в декабре',
    description:
      'Участники прогнозируют значение ключевой ставки Банка России после заключительного заседания совета директоров в декабре',
    resolutionRules:
      'Исход «Да» фиксируется, если опубликованное Банком России значение ключевой ставки составит менее 15%',
    status: 'open',
    eventDate: '2026-12-18T10:30:00Z',
    acceptUntil: '2026-12-18T10:00:00Z',
    participantsCount: 1284,
    outcomes: [
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5163001',
        code: 'YES',
        title: 'Да, ставка будет ниже 15%',
        sortOrder: 1,
        consensusPercent: 44,
      },
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5163002',
        code: 'NO',
        title: 'Нет, ставка будет 15% или выше',
        sortOrder: 2,
        consensusPercent: 56,
      },
    ],
    myPrediction: {
      id: 'a0ddf679-3f14-43b0-950f-97eed7103001',
      shortCode: 'ratePavel',
      proofUrl: '/p/ratePavel',
      outcomeId: 'f177fdad-0b4e-48bb-aee1-b2d1e5163001',
      outcomeTitle: 'Да, ставка будет ниже 15%',
      stakeAmount: 250,
      createdAt: '2026-11-18T09:47:00Z',
      isWin: null,
    },
    resolution: null,
  },
  {
    id: '4b6b9157-878f-4b67-b09f-eab7abf0c004',
    slug: 'streamer-million-subscribers',
    category: 'streamers',
    title: 'Наберёт ли канал 1 миллион подписчиков до Нового года?',
    descriptionSnippet:
      'Счётчик подписчиков должен достичь отметки до 31 декабря',
    description:
      'Прогноз считается исполненным после того, как публичный счётчик канала впервые покажет один миллион подписчиков',
    resolutionRules:
      'Исход определяется по публичному счётчику канала на 31 декабря 2026 года в 23:59 по московскому времени',
    status: 'awaiting_result',
    eventDate: '2026-11-20T20:59:59Z',
    acceptUntil: '2026-11-18T20:59:59Z',
    participantsCount: 936,
    outcomes: [
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5164001',
        code: 'YES',
        title: 'Да, наберёт',
        sortOrder: 1,
        consensusPercent: 53,
      },
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5164002',
        code: 'NO',
        title: 'Нет, не наберёт',
        sortOrder: 2,
        consensusPercent: 47,
      },
    ],
    myPrediction: null,
    resolution: null,
  },
  {
    id: '4b6b9157-878f-4b67-b09f-eab7abf0c005',
    slug: 'urfu-hackathon-students',
    category: 'student_ugc',
    title: 'Примут ли участие в хакатоне более 300 студентов?',
    descriptionSnippet:
      'Количество зарегистрированных участников студенческого хакатона УрФУ',
    description:
      'Прогноз на итоговое число подтверждённых участников студенческого хакатона УрФУ',
    resolutionRules:
      'Исход «Да» фиксируется при наличии в итоговом протоколе не менее 301 подтверждённого участника',
    status: 'resolved',
    eventDate: '2026-11-12T12:00:00Z',
    acceptUntil: '2026-11-10T12:00:00Z',
    participantsCount: 642,
    outcomes: [
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5165001',
        code: 'YES',
        title: 'Да, более 300',
        sortOrder: 1,
        consensusPercent: 67,
      },
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5165002',
        code: 'NO',
        title: 'Нет, 300 или меньше',
        sortOrder: 2,
        consensusPercent: 33,
      },
    ],
    myPrediction: null,
    resolution: {
      winningOutcomeId: 'f177fdad-0b4e-48bb-aee1-b2d1e5165001',
      factSummary: 'В итоговом протоколе зарегистрировано 347 участников',
      sourceUrl: 'https://urfu.ru',
      resolvedAt: '2026-11-12T15:10:00Z',
    },
  },
  {
    id: '4b6b9157-878f-4b67-b09f-eab7abf0c006',
    slug: 'dota-patch-before-december',
    category: 'esports',
    title: 'Выйдет ли крупное обновление Dota 2 до 1 декабря?',
    descriptionSnippet:
      'Учитывается обновление с изменениями баланса героев и предметов',
    description:
      'Прогноз на выпуск крупного игрового обновления Dota 2, которое содержит изменения баланса героев и предметов',
    resolutionRules:
      'Исход «Да» фиксируется после публикации Valve официального списка изменений до указанной даты',
    status: 'awaiting_result',
    eventDate: '2026-12-01T20:59:59Z',
    acceptUntil: '2026-11-30T20:59:59Z',
    participantsCount: 3108,
    outcomes: [
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5166001',
        code: 'YES',
        title: 'Да, обновление выйдет',
        sortOrder: 1,
        consensusPercent: 58,
      },
      {
        id: 'f177fdad-0b4e-48bb-aee1-b2d1e5166002',
        code: 'NO',
        title: 'Нет, обновления не будет',
        sortOrder: 2,
        consensusPercent: 42,
      },
    ],
    myPrediction: null,
    resolution: null,
  },
  // Illustrative scenarios, not a real tournament schedule.
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c007",
    "slug": "cs2-winter-cup-spirit",
    "category": "esports",
    "title": "Победит ли Team Spirit в демофинале Winter Cup по CS2?",
    "descriptionSnippet": "Демо-турнир: Spirit против Falcons, серия до трёх побед",
    "description": "Демонстрационный финал CS2 между Team Spirit и Team Falcons. Серия проходит в формате best of 5; названия команд используются для примера.",
    "resolutionRules": "Да — Team Spirit выигрывает серию минимум на трёх картах. Нет — серию выигрывает Team Falcons. При отмене матча событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-20T17:00:00Z",
    "acceptUntil": "2026-12-20T16:00:00Z",
    "participantsCount": 1079,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000007001",
        "code": "YES",
        "title": "Да, Spirit выиграет серию",
        "sortOrder": 1,
        "consensusPercent": 62
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000007002",
        "code": "NO",
        "title": "Нет, выиграют Falcons",
        "sortOrder": 2,
        "consensusPercent": 38
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c008",
    "slug": "cs2-navi-vitality-three-maps",
    "category": "esports",
    "title": "Сыграют ли NAVI и Vitality все три карты?",
    "descriptionSnippet": "Демо-матч CS2: будет ли решающая третья карта в серии bo3",
    "description": "Учебный сценарий серии best of 3 между NAVI и Vitality. Интересует число сыгранных карт, а не победитель матча.",
    "resolutionRules": "Да — завершённая серия заканчивается со счётом 2:1. Нет — со счётом 2:0. Техническая победа без игры означает отмену события.",
    "status": "open",
    "eventDate": "2026-12-21T15:00:00Z",
    "acceptUntil": "2026-12-21T14:00:00Z",
    "participantsCount": 1216,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000008001",
        "code": "YES",
        "title": "Да, будет третья карта",
        "sortOrder": 1,
        "consensusPercent": 54
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000008002",
        "code": "NO",
        "title": "Нет, хватит двух карт",
        "sortOrder": 2,
        "consensusPercent": 46
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c009",
    "slug": "dota-winter-final-five-games",
    "category": "esports",
    "title": "Дойдёт ли демофинал Dota 2 до пятой карты?",
    "descriptionSnippet": "Демо-турнир: полная серия bo5 или победа за три-четыре карты",
    "description": "Демонстрационная финальная серия Winter Arena по Dota 2 до трёх побед одной из команд.",
    "resolutionRules": "Да — серия завершается со счётом 3:2. Нет — со счётом 3:0 или 3:1. Незавершённая серия не рассчитывается до официального решения.",
    "status": "open",
    "eventDate": "2026-12-22T16:00:00Z",
    "acceptUntil": "2026-12-22T15:00:00Z",
    "participantsCount": 1353,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000009001",
        "code": "YES",
        "title": "Да, сыграют пять карт",
        "sortOrder": 1,
        "consensusPercent": 47
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000009002",
        "code": "NO",
        "title": "Нет, меньше пяти карт",
        "sortOrder": 2,
        "consensusPercent": 53
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c00a",
    "slug": "dota-first-roshan",
    "category": "esports",
    "title": "Заберёт ли Team Spirit первого Рошана на первой карте?",
    "descriptionSnippet": "Демо-матч Dota 2: кто первым получит Aegis",
    "description": "Учебная первая карта матча Team Spirit против BetBoom Team. Прогноз касается команды, убившей первого Рошана.",
    "resolutionRules": "Да — первый Рошан убит командой Team Spirit. Нет — BetBoom Team. Если карта закончится без убийства Рошана, событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-23T14:00:00Z",
    "acceptUntil": "2026-12-23T13:00:00Z",
    "participantsCount": 1490,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000010001",
        "code": "YES",
        "title": "Да, первый Рошан за Spirit",
        "sortOrder": 1,
        "consensusPercent": 58
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000010002",
        "code": "NO",
        "title": "Нет, за BetBoom Team",
        "sortOrder": 2,
        "consensusPercent": 42
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c00b",
    "slug": "valorant-overtime",
    "category": "esports",
    "title": "Будет ли овертайм на первой карте демофинала Valorant?",
    "descriptionSnippet": "Демо-турнир: сравняются ли команды при счёте 12:12",
    "description": "Демонстрационный финал Campus Valorant Cup. Прогноз касается только первой полностью сыгранной карты.",
    "resolutionRules": "Да — счёт достигает 12:12 и начинается овертайм. Нет — карта завершается в основное время. При переигровке учитывается новая полностью сыгранная карта.",
    "status": "open",
    "eventDate": "2026-12-24T17:00:00Z",
    "acceptUntil": "2026-12-24T16:00:00Z",
    "participantsCount": 1627,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000011001",
        "code": "YES",
        "title": "Да, будет овертайм",
        "sortOrder": 1,
        "consensusPercent": 39
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000011002",
        "code": "NO",
        "title": "Нет, основного времени хватит",
        "sortOrder": 2,
        "consensusPercent": 61
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c00c",
    "slug": "lol-first-dragon",
    "category": "esports",
    "title": "Заберёт ли T1 первого дракона в демоматче LoL?",
    "descriptionSnippet": "Демо-матч: T1 против G2, первая карта серии",
    "description": "Учебный сценарий матча League of Legends между T1 и G2. Прогноз касается первого убитого дракона на первой карте.",
    "resolutionRules": "Да — первого дракона убивает T1. Нет — G2. Если дракон не убит до завершения карты, событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-25T13:00:00Z",
    "acceptUntil": "2026-12-25T12:00:00Z",
    "participantsCount": 1764,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000012001",
        "code": "YES",
        "title": "Да, дракон за T1",
        "sortOrder": 1,
        "consensusPercent": 64
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000012002",
        "code": "NO",
        "title": "Нет, дракон за G2",
        "sortOrder": 2,
        "consensusPercent": 36
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c00d",
    "slug": "rocket-league-seven-games",
    "category": "esports",
    "title": "Дойдёт ли демофинал Rocket League до седьмой игры?",
    "descriptionSnippet": "Демо-турнир: решающая игра в серии best of 7",
    "description": "Демонстрационная серия Rocket League до четырёх побед. Учитывается полное число сыгранных игр финала.",
    "resolutionRules": "Да — финальный счёт 4:3. Нет — серия заканчивается 4:0, 4:1 или 4:2. При отмене серии событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-26T16:00:00Z",
    "acceptUntil": "2026-12-26T15:00:00Z",
    "participantsCount": 1901,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000013001",
        "code": "YES",
        "title": "Да, сыграют семь игр",
        "sortOrder": 1,
        "consensusPercent": 43
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000013002",
        "code": "NO",
        "title": "Нет, серия закончится раньше",
        "sortOrder": 2,
        "consensusPercent": 57
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c00e",
    "slug": "apex-final-points",
    "category": "esports",
    "title": "Наберёт ли команда «Север» 60 очков в демофинале Apex?",
    "descriptionSnippet": "Демо-турнир Apex Legends: сумма очков за шесть матчей",
    "description": "Вымышленная команда «Север» играет шесть матчей демонстрационного финала. Считаются очки за место и устранения по итоговой таблице.",
    "resolutionRules": "Да — итоговая сумма очков команды не меньше 60. Нет — меньше 60. При сокращении финала до менее чем шести матчей событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-27T15:00:00Z",
    "acceptUntil": "2026-12-27T14:00:00Z",
    "participantsCount": 238,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000014001",
        "code": "YES",
        "title": "Да, 60 очков или больше",
        "sortOrder": 1,
        "consensusPercent": 51
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000014002",
        "code": "NO",
        "title": "Нет, меньше 60 очков",
        "sortOrder": 2,
        "consensusPercent": 49
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c00f",
    "slug": "starcraft-reverse-sweep",
    "category": "esports",
    "title": "Отыграется ли игрок «Орион» с 0:2 в демосерии StarCraft II?",
    "descriptionSnippet": "Демо-сценарий: камбэк в серии до трёх побед",
    "description": "Вымышленный игрок «Орион» проиграл первые две карты демонстрационной серии best of 5. Прогноз принимается до начала третьей карты.",
    "resolutionRules": "Да — «Орион» выигрывает оставшиеся три карты и серию 3:2. Нет — соперник выигрывает хотя бы одну из оставшихся карт. Техническое завершение отменяет событие.",
    "status": "open",
    "eventDate": "2026-12-28T16:00:00Z",
    "acceptUntil": "2026-12-28T15:00:00Z",
    "participantsCount": 375,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000015001",
        "code": "YES",
        "title": "Да, камбэк до 3:2",
        "sortOrder": 1,
        "consensusPercent": 24
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000015002",
        "code": "NO",
        "title": "Нет, серия проиграна",
        "sortOrder": 2,
        "consensusPercent": 76
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c010",
    "slug": "overwatch-control-map",
    "category": "esports",
    "title": "Выиграет ли «Вектор» обе точки на демокарте Overwatch 2?",
    "descriptionSnippet": "Демо-матч: победа 2:0 на карте режима «Контроль»",
    "description": "Вымышленная команда «Вектор» играет демонстрационную карту в режиме «Контроль». Для исхода важен счёт раундов на этой карте.",
    "resolutionRules": "Да — «Вектор» выигрывает карту 2:0. Нет — любой другой результат полностью сыгранной карты. При отмене карты событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-29T17:00:00Z",
    "acceptUntil": "2026-12-29T16:00:00Z",
    "participantsCount": 512,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000016001",
        "code": "YES",
        "title": "Да, победа 2:0",
        "sortOrder": 1,
        "consensusPercent": 46
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000016002",
        "code": "NO",
        "title": "Нет, другой счёт",
        "sortOrder": 2,
        "consensusPercent": 54
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c011",
    "slug": "cs2-pistol-rounds",
    "category": "esports",
    "title": "Выиграет ли «Импульс» обе пистолетки на демокарте CS2?",
    "descriptionSnippet": "Демо-матч: первые раунды обеих половин",
    "description": "Вымышленная команда «Импульс» играет одну демонстрационную карту CS2. Учитываются первые раунды первой и второй половин основного времени.",
    "resolutionRules": "Да — «Импульс» выигрывает оба пистолетных раунда. Нет — проигрывает хотя бы один. Если вторая половина не сыграна, событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-30T14:00:00Z",
    "acceptUntil": "2026-12-30T13:00:00Z",
    "participantsCount": 649,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000017001",
        "code": "YES",
        "title": "Да, обе пистолетки",
        "sortOrder": 1,
        "consensusPercent": 31
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000017002",
        "code": "NO",
        "title": "Нет, максимум одну",
        "sortOrder": 2,
        "consensusPercent": 69
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c012",
    "slug": "dota-forty-minute-map",
    "category": "esports",
    "title": "Продлится ли первая карта демофинала Dota 2 дольше 40 минут?",
    "descriptionSnippet": "Демо-турнир: длительность карты по внутриигровому таймеру",
    "description": "Учебная первая карта финала Winter Arena. Продолжительность берётся из итогового экрана игры; паузы вне игрового таймера не считаются.",
    "resolutionRules": "Да — длительность карты строго больше 40:00. Нет — 40:00 или меньше. При отмене или техническом завершении карта не учитывается.",
    "status": "open",
    "eventDate": "2027-01-03T16:00:00Z",
    "acceptUntil": "2027-01-03T15:00:00Z",
    "participantsCount": 786,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000018001",
        "code": "YES",
        "title": "Да, дольше 40 минут",
        "sortOrder": 1,
        "consensusPercent": 57
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000018002",
        "code": "NO",
        "title": "Нет, 40 минут или меньше",
        "sortOrder": 2,
        "consensusPercent": 43
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c013",
    "slug": "streamer-cs2-ten-wins",
    "category": "streamers",
    "title": "Одержит ли стример «Пиксель» 10 побед за демомарафон CS2?",
    "descriptionSnippet": "Демо-челлендж: победы за один восьмичасовой эфир",
    "description": "Вымышленный стример «Пиксель» проводит восьмичасовой демомарафон. Считаются только полностью завершённые рейтинговые матчи в пределах эфира.",
    "resolutionRules": "Да — за восемь часов завершено не меньше десяти победных матчей. Нет — меньше десяти. При прерывании эфира более чем на час событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-21T20:00:00Z",
    "acceptUntil": "2026-12-21T19:00:00Z",
    "participantsCount": 923,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000019001",
        "code": "YES",
        "title": "Да, минимум 10 побед",
        "sortOrder": 1,
        "consensusPercent": 36
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000019002",
        "code": "NO",
        "title": "Нет, меньше 10 побед",
        "sortOrder": 2,
        "consensusPercent": 64
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c014",
    "slug": "streamer-speedrun-hour",
    "category": "streamers",
    "title": "Пройдёт ли «Лис» демочеллендж на скорость быстрее часа?",
    "descriptionSnippet": "Демо-забег: полное прохождение без загрузки сохранений",
    "description": "Вымышленный стример «Лис» выполняет показательный забег в согласованной категории. Итоговое время фиксируется непрерывным таймером эфира.",
    "resolutionRules": "Да — финиш достигнут раньше 1:00:00 без нарушения правил. Нет — время не меньше часа либо попытка завершена неудачно. Технический обрыв записи отменяет событие.",
    "status": "open",
    "eventDate": "2026-12-22T19:00:00Z",
    "acceptUntil": "2026-12-22T18:00:00Z",
    "participantsCount": 1060,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000020001",
        "code": "YES",
        "title": "Да, быстрее часа",
        "sortOrder": 1,
        "consensusPercent": 61
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000020002",
        "code": "NO",
        "title": "Нет, час или дольше",
        "sortOrder": 2,
        "consensusPercent": 39
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c015",
    "slug": "campus-football-final",
    "category": "student_ugc",
    "title": "Забьют ли команды больше трёх голов в демофинале студлиги?",
    "descriptionSnippet": "Демо-футбол: «Физтех» против «Энергии», основное время",
    "description": "Вымышленные студенческие команды «Физтех» и «Энергия» встречаются в показательном финале. Прогноз касается суммы голов за два тайма.",
    "resolutionRules": "Да — в основное время с добавленными минутами забито минимум четыре гола. Нет — не больше трёх. Дополнительное время и серия пенальти не учитываются.",
    "status": "open",
    "eventDate": "2026-12-23T15:00:00Z",
    "acceptUntil": "2026-12-23T14:00:00Z",
    "participantsCount": 1197,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000021001",
        "code": "YES",
        "title": "Да, минимум четыре гола",
        "sortOrder": 1,
        "consensusPercent": 49
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000021002",
        "code": "NO",
        "title": "Нет, не больше трёх",
        "sortOrder": 2,
        "consensusPercent": 51
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c016",
    "slug": "campus-basketball-final",
    "category": "student_ugc",
    "title": "Наберут ли команды 150 очков в демофинале по баскетболу?",
    "descriptionSnippet": "Демо-студлига: общий тотал с учётом овертайма",
    "description": "Вымышленные команды «Политех» и «Горизонт» играют демонстрационный баскетбольный финал. Считается сумма очков обеих команд.",
    "resolutionRules": "Да — итоговая сумма с учётом всех овертаймов не меньше 150. Нет — меньше 150. Если матч не доигран, событие отменяется.",
    "status": "open",
    "eventDate": "2026-12-24T16:00:00Z",
    "acceptUntil": "2026-12-24T15:00:00Z",
    "participantsCount": 1334,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000022001",
        "code": "YES",
        "title": "Да, 150 очков или больше",
        "sortOrder": 1,
        "consensusPercent": 55
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000022002",
        "code": "NO",
        "title": "Нет, меньше 150 очков",
        "sortOrder": 2,
        "consensusPercent": 45
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c017",
    "slug": "campus-cs2-qualifier",
    "category": "student_ugc",
    "title": "Выйдет ли «Политех» из группы демотурнира по CS2?",
    "descriptionSnippet": "Демо-квалификация: итоговое место в группе из четырёх команд",
    "description": "Вымышленная студенческая команда «Политех» участвует в демонстрационной группе. В плей-офф выходят две лучшие команды.",
    "resolutionRules": "Да — «Политех» занимает первое или второе место после всех тай-брейков. Нет — третье или четвёртое. Отменённая квалификация не рассчитывается.",
    "status": "awaiting_result",
    "eventDate": "2026-12-11T18:00:00Z",
    "acceptUntil": "2026-12-11T17:00:00Z",
    "participantsCount": 1471,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000023001",
        "code": "YES",
        "title": "Да, выйдет в плей-офф",
        "sortOrder": 1,
        "consensusPercent": 68
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000023002",
        "code": "NO",
        "title": "Нет, останется в группе",
        "sortOrder": 2,
        "consensusPercent": 32
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
  {
    "id": "4b6b9157-878f-4b67-b09f-eab7abf0c018",
    "slug": "streamer-charity-showmatch",
    "category": "streamers",
    "title": "Сыграют ли все участники демошоу-матча хотя бы по одной карте?",
    "descriptionSnippet": "Демо-шоу: пять стримеров, ротация состава на трёх картах",
    "description": "Вымышленный демонстрационный шоу-матч с пятью приглашёнными стримерами. Проверяется участие каждого в хотя бы одной полностью сыгранной карте.",
    "resolutionRules": "Да — каждый из пяти заявленных участников сыграл хотя бы одну полную карту. Нет — хотя бы один не сыграл ни одной. При отмене шоу-матча событие отменяется.",
    "status": "awaiting_result",
    "eventDate": "2026-12-10T18:00:00Z",
    "acceptUntil": "2026-12-10T17:00:00Z",
    "participantsCount": 1608,
    "outcomes": [
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000024001",
        "code": "YES",
        "title": "Да, сыграют все пятеро",
        "sortOrder": 1,
        "consensusPercent": 73
      },
      {
        "id": "f177fdad-0b4e-48bb-aee1-000000024002",
        "code": "NO",
        "title": "Нет, состав будет неполным",
        "sortOrder": 2,
        "consensusPercent": 27
      }
    ],
    "myPrediction": null,
    "resolution": null
  },
]
