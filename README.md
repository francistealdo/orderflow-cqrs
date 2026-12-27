# OrderFlow

OrderFlow is a .NET 10 project that explores how to keep order data consistent as an application grows. Two questions drive the design. What happens when two requests try to change the same order? What should a customer see if their order has been saved but hasn't appeared in their order history yet?

## Current status

The solution contains two .NET 10 hosts. `OrderFlow.Api` serves the sample `GET /weatherforecast` endpoint and exposes OpenAPI in development. `OrderFlow.Worker` starts independently and waits for shutdown. No background jobs are registered yet.

To run the worker from the repository root, use `dotnet run --project src/OrderFlow.Worker`. Press Ctrl+C to stop it. The API can run without the worker.

`OrderFlow.BuildingBlocks.Domain` provides entity identity, aggregate versioning, pending domain events, and a domain exception. Run `dotnet test OrderFlow.slnx` from the repository root to check these behaviors.

`OrderFlow.BuildingBlocks.Application` defines typed commands, queries, and their asynchronous handlers. Write handlers can use `IUnitOfWork.SaveChangesAsync` to persist a module's pending changes.

The business modules, database access, and outbox processing are still pending.

## Scope

The first workflow will be placing an order. The API will check that the customer exists, validate each item against the catalog, and calculate the total on the server. Each order will keep the unit prices used at checkout so that a later price change won't rewrite a customer's purchase history.

The API and worker will run as separate processes and share the same business modules. Each module will own its data and expose a small set of operations to the others.

| Module | Responsibilities |
| --- | --- |
| **Orders** | Create orders, enforce valid status changes, and provide order details and customer history. |
| **Catalog** | Manage products and supply current prices when an order is placed. |
| **Customers** | Manage customer records and verify that a customer exists. |

The initial scope excludes payment processing, shipping integrations, and enterprise authentication. The goal is to run the full workflow locally without cloud services, an external database server, or a message broker.

## Proposed architecture

OrderFlow will use Command Query Responsibility Segregation (CQRS). Commands will change business state, while queries will return data shaped for callers. The first implementation can share a SQLite database while keeping the handlers separate.

Once the read and write databases split, placing an order will follow this path.

1. **Save the order.** The command handler will use EF Core to save the order and an outbox message in the same SQLite transaction. If the transaction fails, neither change will persist.
2. **Update the read model.** A background worker will poll the outbox and apply each change to a separate SQLite read database. Reprocessing a message after a restart must leave the same result.
3. **Read the order.** Query handlers will use Dapper to fetch order details and history from the read database. A successful write may take a moment to appear in these results.

For concurrent updates, each order will carry a numeric version. If two requests load the same version and one confirms the order, the other must detect the conflict before it can overwrite that decision.

## Work remaining

- [ ] Replace the sample endpoint and establish the Orders and Catalog module boundaries.
- [ ] Implement and test order creation and retrieval using EF Core, Dapper, and temporary SQLite databases.
- [ ] Introduce separate databases alongside the outbox and projection worker. Test concurrent updates against the same order.
- [ ] Test recovery after a worker restart, including duplicate messages, missing versions, and out-of-order delivery.
- [ ] Add the Customers module and complete the order history workflow.
- [ ] Add CI, architecture tests, and monitoring for projection lag and failed messages.

Redis caching can wait until the SQLite workflow is reliable and there's a measurable reason to cache reads.

## Open decisions

- What should `GET` return when an order has been saved but its read model is still pending?
- Which currency and rounding rules should apply to order totals?
- How should a fresh checkout create, migrate, and seed the local databases?
- Should controllers receive handlers directly through dependency injection or use a mediator?
