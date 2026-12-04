# What changed

Comparing `samples/axon-before.svg` with `samples/axon-after.svg`.

| | Added | Changed | Removed |
| --- | ---: | ---: | ---: |
| Classes | 3 | 17 | 1 |
| Members | 44 | 5 | 7 |
| Relationships | 3 | – | 0 |

## Added classes

- `WrappedDuplicateCommandHandlerCallbackResolver`
- `WrappedCommandHandlerCallback`
- `Unit`

## Removed classes

- `QueryResponseMessageExtensions`

## Changed classes

### `IDuplicateCommandHandlerResolver`

- Changed `Resolve(commandName:string, registeredHandler:IMessageHandler, candidateHandler:IMessageHandler) : IMessageHandler` to `Resolve(commandName:string, registeredHandler:MessageHandler<ICommandMessage<object>>, candidateHandler:MessageHandler<ICommandMessage<object>>) : MessageHandler<ICommandMessage<object>>`

### `SimpleQueryBus`

- Changed `«async» QueryAsync(query:IQueryMessage<TQuery, TResponse>) : Task<IQueryResponseMessage<TResponse>>` to `«async» QueryAsync(query:IQueryMessage<object, TResponse>) : Task<IQueryResponseMessage<TResponse>>`

### `IQueryBus`

- Removed `SubscribeAsync(queryName:string, responseType:Type, handler:MessageHandler<TMessage>) : Task<IAsyncDisposable>`
- Removed `QueryAsync(query:IQueryMessage<TQuery, TResponse>) : Task<IQueryResponseMessage<TResponse>>`
- Removed `ScatterGatherAsync(query:IQueryMessage<object, TResponse>) : IAsyncEnumerable<IQueryResponseMessage<TResponse>>`

### `ICommandBus`

- Added `SubscribeAsync(commandName:string, handler:MessageHandler<ICommandMessage<object>>) : Task<IAsyncDisposable>`
- Added `SubscribeAsync(commandName:string, handler:MessageHandlerCallback<ICommandMessage<object>>) : Task<IAsyncDisposable>`
- Removed `SubscribeAsync(commandName:string, handler:IMessageHandler) : Task<IAsyncDisposable>`

### `SimpleCommandBus`

- Added `SimpleCommandBus(duplicateCommandHandlerResolver:DuplicateCommandHandlerCallbackResolver)`
- Changed `«readonly» subscriptions : ConcurrentDictionary<string, IMessageHandler>` to `«readonly» subscriptions : ConcurrentDictionary<string, MessageHandler<ICommandMessage<object>>>`
- Changed `SubscribeAsync(commandName:string, handler:IMessageHandler) : Task<IAsyncDisposable>` to `SubscribeAsync(commandName:string, handler:MessageHandler<ICommandMessage<object>>) : Task<IAsyncDisposable>`
- Changed `«virtual» «async» HandleAsync(command:ICommandMessage<object>, handler:IMessageHandler) : Task<IResultMessage<TResult>>` to `«virtual» «async» HandleAsync(command:ICommandMessage<object>, handler:MessageHandler<ICommandMessage<object>>) : Task<IResultMessage<TResult>>`

### `` GenericQueryResponseMessage`1 ``

- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IQueryResponseMessage<TResult>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IQueryResponseMessage<TResult>`

### `` GenericResultMessage`1 ``

- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IResultMessage<TPayload>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IResultMessage<TPayload>`

### `` IQueryResponseMessage`1 ``

- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IResultMessage<TResult>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IResultMessage<TResult>`
- Added `«new» WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IQueryResponseMessage<TResult>`
- Added `«new» AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IQueryResponseMessage<TResult>`

### `` IQueryMessage`2 ``

- Added `Payload : TPayload «get»`
- Added `«new» Payload : TPayload «get»`

### `` IEventMessage`1 ``

- Added `Payload : TPayload «get»`
- Added `«new» Payload : TPayload «get»`
- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IMessage<TPayload>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IMessage<TPayload>`
- Added `«new» WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IEventMessage<TPayload>`
- Added `«new» AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IEventMessage<TPayload>`

### `` GenericCommandMessage`1 ``

- Added `«new» Payload : TPayload «get»`
- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : ICommandMessage<TPayload>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : ICommandMessage<TPayload>`
- Added `«override» WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : GenericCommandMessage<TPayload>`
- Added `«override» AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : GenericCommandMessage<TPayload>`
- Removed `«override» WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IMessage<TPayload>`
- Removed `«override» AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IMessage<TPayload>`

### `` ICommandMessage`1 ``

- Added `Payload : TPayload «get»`
- Added `«new» Payload : TPayload «get»`
- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IMessage<TPayload>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IMessage<TPayload>`
- Added `«new» WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : ICommandMessage<TPayload>`
- Added `«new» AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : ICommandMessage<TPayload>`

### `` IResultMessage`1 ``

- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IMessage<TResult>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IMessage<TResult>`
- Added `«new» WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IResultMessage<TResult>`
- Added `«new» AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IResultMessage<TResult>`
- Removed `IsExceptional : bool «get»`

### `` GenericEventMessage`1 ``

- Added `«new» Payload : TPayload «get»`
- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IEventMessage<TPayload>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IEventMessage<TPayload>`

### `` GenericCommandResultMessage`1 ``

- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : ICommandResultMessage<TResult>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : ICommandResultMessage<TResult>`

### `` ICommandResultMessage`1 ``

- Added `WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IResultMessage<TResult>`
- Added `AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : IResultMessage<TResult>`
- Added `«new» WithMetaData(metaData:ICollection<KeyValuePair<string, object>>) : ICommandResultMessage<TResult>`
- Added `«new» AndMetaData(metaData:ICollection<KeyValuePair<string, object>>) : ICommandResultMessage<TResult>`

### `` GenericQueryMessage`2 ``

- Added `«new» Payload : TPayload «get»`

## Relationships

- Added `IDuplicateCommandHandlerResolver` → `WrappedDuplicateCommandHandlerCallbackResolver`
- Added `` MessageHandler`1 `` → `WrappedCommandHandlerCallback` `<ICommandMessage<object>>`
- Added `` IEquatable`1 `` → `WrappedCommandHandlerCallback` `<WrappedCommandHandlerCallback>`
