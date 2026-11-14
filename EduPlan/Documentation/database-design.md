# Database Design

The EduPlan database follows the Third Normal Form.

## Main tables

- AspNetUsers
- Materials
- Orders
- OrderItems
- Payments
- PaymentHistories
- Reviews

## Normalization

Each table has a primary key.
Each column contains atomic values.
There are no repeating groups.
Non-key attributes depend on the whole primary key.
Relationships are represented through foreign keys.

`Orders` does not store a redundant `TotalAmount` column. The order total is
calculated from the immutable prices in `OrderItems`. Payment amounts are
stored only in `PaymentHistories`, which records each payment lifecycle event
(`created`, `paid`, `failed`, `refunded` or `cancelled`) independently.