# Система Чата с поддержкой фотографий

## Описание
Полнофункциональная система чата с поддержкой:
- Групповых чатов, связанных с фильмами
- Личных чатов между пользователями
- Отправки текстовых сообщений и изображений
- Редактирования и удаления сообщений администраторами
- Хранения сообщений в базе данных PostgreSQL
- Real-time обновлений через SignalR

## Структура проекта

### Backend (BlazorPracticeApp.Api)

#### Models
- **Chat**: Модель чата (групповой или личный)
- **ChatMessage**: Модель сообщения с поддержкой текста и изображений
- **ChatParticipant**: Модель участника чата

#### Services
- **ChatService**: Основной сервис для работы с чатами
  - GetUserChatsAsync - получить все чаты пользователя
  - GetMovieChatsAsync - получить чаты по фильму
  - SendMessageAsync - отправить сообщение
  - UpdateMessageAsync - обновить сообщение (только автор или администратор)
  - DeleteMessageAsync - удалить сообщение (только автор или администратор)

#### Controllers
- **ChatsController**: REST API для чатов
  - GET /api/chats/user/{userId} - получить чаты пользователя
  - GET /api/chats/movie/{movieId} - получить чаты фильма
  - GET /api/chats/{chatId} - получить чат по ID
  - GET /api/chats/{chatId}/messages - получить сообщения чата

#### Hubs
- **ChatHub**: SignalR Hub для real-time общения
  - GetUserChatsList() - загрузить список чатов
  - JoinChat(chatId) - присоединиться к чату
  - LeaveChat(chatId) - покинуть чат
  - SendMessage(chatId, content, imageUrl) - отправить сообщение
  - UpdateMessage(messageId, content, imageUrl) - обновить сообщение
  - DeleteMessage(messageId) - удалить сообщение
  - CreateChat(dto) - создать новый чат
  - CreatePrivateChat(recipientId) - создать личный чат

### Frontend (BlazorPracticeApp)

#### Services
- **ChatSignalRService**: Клиентский сервис для работы с SignalR
  - ConnectAsync(token) - подключиться к хабу
  - GetUserChatsAsync() - получить чаты текущего пользователя
  - SendMessageAsync() - отправить сообщение
  - UpdateMessageAsync() - обновить сообщение
  - DeleteMessageAsync() - удалить сообщение

#### Pages
- **ChatPage.razor**: Главная страница чатов
  - Список чатов слева
  - Окно сообщений справа
  - Форма создания чатов
  - Поиск пользователей для личных чатов

## Как использовать

### Создание чата
1. Нажмите кнопку "+ Создать чат"
2. Введите название чата
3. (Опционально) Введите ID фильма для группового чата
4. Нажмите "Создать"

### Создание личного чата
1. Нажмите "+ Создать чат"
2. Отметьте чекбокс "Личный чат"
3. Найдите пользователя через поле поиска
4. Нажмите "Создать"

### Отправка сообщения
1. Выберите чат из списка
2. Введите текст сообщения
3. (Опционально) Введите URL изображения
4. Нажмите "Отправить" или клавиша Enter

### Редактирование сообщения
1. Наведите на сообщение
2. Нажмите кнопку ✏️
3. Отредактируйте содержимое
4. Нажмите "Сохранить"

### Удаление сообщения
1. Наведите на сообщение
2. Нажмите кнопку 🗑️
3. Подтвердите удаление

## Разрешения

### Редактирование сообщений
- Автор сообщения может редактировать свои сообщения
- Администраторы (RoleId = 1) могут редактировать любые сообщения

### Удаление сообщений
- Автор сообщения может удалять свои сообщения
- Администраторы могут удалять любые сообщения

## Технологии

### Backend
- ASP.NET Core 8
- Entity Framework Core
- PostgreSQL
- SignalR
- JWT Authentication

### Frontend
- Blazor WebAssembly
- SignalR Client
- Bootstrap CSS

## API Endpoints

```
POST /api/chats - создать чат
GET /api/chats/user/{userId} - получить чаты пользователя
GET /api/chats/movie/{movieId} - получить чаты фильма
GET /api/chats/{chatId} - получить чат
GET /api/chats/{chatId}/messages - получить сообщения
DELETE /api/chats/{messageId} - удалить сообщение
```

## SignalR Events

### Отправляемые события
- `GetUserChatsList` - загрузить список чатов
- `JoinChat` - присоединиться к чату
- `SendMessage` - отправить сообщение
- `UpdateMessage` - обновить сообщение
- `DeleteMessage` - удалить сообщение

### Получаемые события
- `UserChatsListLoaded` - список чатов загружен
- `ChatMessagesLoaded` - сообщения загружены
- `MessageReceived` - новое сообщение получено
- `MessageUpdated` - сообщение обновлено
- `MessageDeleted` - сообщение удалено
- `Error` - ошибка на сервере

## Примеры использования

### Получение чатов пользователя
```csharp
await chatService.GetUserChatsAsync();
```

### Отправка сообщения с изображением
```csharp
await chatService.SendMessageAsync(
    chatId: 1,
    content: "Отличный фильм!",
    imageUrl: "https://example.com/image.jpg"
);
```

### Обновление сообщения
```csharp
await chatService.UpdateMessageAsync(
    messageId: 5,
    content: "Исправленное сообщение",
    imageUrl: null
);
```

## Безопасность

- Все операции требуют аутентификацию через JWT token
- Token передается в query параметре при подключении к SignalR
- Разрешения проверяются на сервере перед каждой операцией
- Администраторы имеют расширенные права на редактирование и удаление

## Будущие улучшения

- Поддержка загрузки файлов на сервер
- Индикаторы печати
- Реакции на сообщения (лайки, эмодзи)
- История удаленных сообщений
- Поиск по сообщениям
- Пинирование важных сообщений
