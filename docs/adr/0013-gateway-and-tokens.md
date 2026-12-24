# 13. One door to the outside, and tokens that every service checks itself

## Context

One application served the web interface, issued the tokens and did everything else. More services are to come. A
browser should not have to know which of them is where, and a service should not have to believe that somebody
before it has checked who is asking.

## Decision

**A gateway is the only application that can be reached from outside.** It serves the web interface, and passes
everything under `/api` on to the service that is responsible for it. It is built with
[YARP](https://github.com/dotnet/yarp), and which path belongs to which service is written in its settings.

- It knows no rules and no database. A test makes sure that it stays like that.
- It slows down whoever guesses passwords. Only the gateway sees who is asking: to the services, all requests come
  from the same address.
- When a service does not answer, the gateway says so in the same form as every other refusal, and everything that
  does not need this service goes on.
- What the services only tell each other cannot be reached through it, such as their keys and their state of health.

**Every service checks the tokens itself.** The ledger signs them with a private key that never leaves it (ES256). It
publishes the public key that belongs to it where OpenID Connect expects it. With that key a service can check a
token without asking anybody, but it cannot issue one.

## Alternatives

- **Checking the tokens only in the gateway** is less work. But whoever finds a way around the gateway could then be
  anybody.
- **One password for all services** (HS256) is what the first version used, for itself alone. Whoever can check such a
  token can also issue one, so every service would be one more place from which the password can leak.
- **nginx, Kong or Envoy** do the same, and more. YARP is a library inside an ASP.NET Core application, so the limits,
  the form of an error, the measurements and the tests are the same here as everywhere else.

## Consequences

- Every request makes one more stop. With a hundred payments per second, 95 % of them were done within 10 ms instead
  of 8, on the same computer as in [record 12](0012-load-test.md).
- Without the gateway, nothing works. It keeps nothing in memory that would be missed, so any number of them can run.
- To the services it makes no difference who issues the tokens. When a product such as Keycloak takes over, they get
  another address for the keys.
