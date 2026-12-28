# How services send notifications

**Status: decided, option B, with Azure Storage queues.** The project runs on Azure, so the queue is an Azure service and not a RabbitMQ container. Events are in `shared/Contracts/`, the code is in `shared/Common/Messaging/`, and Azurite is the local queue in Docker Compose. Notification turns events into email (`services/Notification/README.md`, "Events"). The HTTP endpoint stays for simple cases. The text below is the original comparison.

The Notification service (`services/Notification/`, port 5005) sends email. Today it has one internal endpoint, `POST /notifications/email` `{ to, subject, body }`, protected by the `X-Api-Key` header, and no gateway route. `shared/Contracts/` is meant for events between services and is still empty. Property, Brokerage and Sales will need to send mail when something happens in their part, so the team has to pick one way to do it before the first service needs it.

The mails themselves are up to the service owners; examples only: "your offer was accepted", "you were outbid", "the contract is ready to sign".

## Options

### A. Direct HTTP call with the key (works today)

The service calls `POST http://notification:8080/notifications/email` (inside Docker Compose; `http://host.docker.internal:5005` from the Dev Container) with `X-Api-Key`.

- Each sending service adds an interface in Core (for example `INotificationClient.SendEmailAsync(to, subject, body)`) and a typed `HttpClient` in Infrastructure, with the base address and the key from configuration (`Notification:BaseUrl`, `Notification:ApiKey`). Tests use a fake.
- Send the mail **after** the database change is saved. If Notification or the mail server is down, the call fails (`503`, timeout): log it and finish the request anyway; a lost mail must not undo an accepted offer.
- Nothing new to install or learn. The cost: a mail sent while Notification is down is lost, and every sending service knows the Notification address and the key.

### B. Message queue (RabbitMQ)

A message queue is a mailbox between services: the sender drops an event (for example `OfferAccepted { OfferId, BuyerEmail }`) and goes on; Notification picks it up when it can, and the queue keeps it until then.

- Event classes go to `shared/Contracts/`; a RabbitMQ container goes to Docker Compose; each sender publishes, and Notification subscribes and turns each event into a mail.
- Senders do not know Notification exists, and no mail is lost while it is down. Other services can listen to the same events later (for example Review).
- The cost: a new container, a .NET messaging library and its concepts (exchanges, queues, retries) for the whole team, and harder debugging. Library choice: the plain `RabbitMQ.Client` or MassTransit (check the license of the version you pick; newer major versions are paid).

### C. "To send" table in the database (outbox)

Each sending service writes a row into its own table (for example `property_outbox`) in the same transaction as the business change; Notification reads the new rows every few seconds and sends them.

- No new container, and no mail is lost: the row is saved together with the change.
- The cost: Notification has no database today and would read the tables of every other service, which ties the services together; the polling, the "sent" flag and the retries are our own code.

## Comparison

| | A. HTTP call | B. Queue | C. Outbox table |
|---|---|---|---|
| Works today | ✓ | — | — |
| New container | — | ✓ RabbitMQ | — |
| Mail kept while Notification is down | — | ✓ | ✓ |
| Sender does not need to know Notification | — | ✓ | — |
| Extra code in each sending service | small client | publish events | table + insert |
| New things to learn | — | queue + library | — |

## Recommendation

**A now, B later if there is time.** For a seminar project the HTTP call is enough, it already runs in Compose with tests, and a lost mail during a demo is not a real risk. If the team later wants events (more listeners, no lost mail), the client interface from A is the seam: its Infrastructure class publishes an event instead of calling HTTP, and the business code stays the same.

## To decide as a team

1. A, B or C.
2. For A: one shared client project (`shared/`) or one small client per service.
3. Which mails each service sends, and who writes the texts.

## Consequences (if A is chosen)

- Each sending service gets `Notification:BaseUrl` and `Notification:ApiKey` in its settings, and Compose passes `NOTIFICATION_API_KEY` to it.
- `shared/Contracts/` stays empty until the team moves to events.
- `docs/new-service.md` gets a short "Sending email" section with the client.
