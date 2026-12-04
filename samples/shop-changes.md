# What changed

Comparing `samples/shop-before.puml` with `samples/shop-after.puml`.

| | Added | Changed | Removed |
| --- | ---: | ---: | ---: |
| Classes | 1 | 2 | 1 |
| Members | 2 | 1 | 1 |
| Relationships | 1 | – | 1 |

## Added classes

- `Payment`

## Removed classes

- `Invoice`

## Changed classes

### `Customer`

- Added `+ Phone : string`

### `Order`

- Added `+ Ship(to:Address) : void`
- Changed `+ Total : int` to `+ Total : decimal`
- Removed `+ Cancel() : void`

## Relationships

- Added `Order` → `Payment` `paid by`
- Removed `Order` → `Invoice`
