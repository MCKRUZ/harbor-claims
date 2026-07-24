# How FNOL Intake & Duplicate Reconciliation Works Today

*Notes put together by Claims Ops so the vendor understands what actually happens on the floor.
Written 4/9/2026. This is the current state, warts and all — not how we wish it worked.*

---

## Who does what

We take First Notice of Loss through three doors:

1. **Phone (call center)** — Tomás and the rest of the FNOL intake reps. Policyholder calls in, rep
   keys the loss into the claims system while they're on the line.
2. **Web self-service portal** — policyholder logs in themselves and files. This is the channel that
   usually has the photos attached, because people take pictures on their phone and it's easier to
   upload than to describe damage over the phone.
3. **Independent agents** — the agent files on behalf of their client, usually because the client
   called the agent's office instead of us.

Volume runs around 3,200 FNOLs a month across all three. It's not evenly split — see the metrics
sheet Ops pulled separately.

## The thing that goes wrong

Every report opens a **new claim**. The system doesn't know that Monday's phone call and Tuesday's
web upload are the same loss. So we get two claim files for one loss event. The classic case:

> Policyholder has a water loss. Calls it in Monday — Tomás opens claim, takes the basics, no photos
> because they're standing in their kitchen. Tuesday the same policyholder logs into the portal to
> add the photos, and because the portal opens a fresh claim, now there are two claims for one
> kitchen.

Multiply that across the month and it adds up. The measured duplicate rate is about 12% of FNOLs
(again, see the metrics sheet — that's the number out of the claims system, not a guess).

## Why we can't just match on policy number

Here's the wrinkle that makes this hard, and honestly the thing I most want the vendor to understand
before they promise us the moon:

**A big chunk of our FNOLs come in with NO policy number.** Roughly 28% at intake. It happens most on
phone and agent intakes:

- Someone calls in a panic from the side of the road after an accident and does not have their policy
  number memorized. Tomás takes the loss anyway — you don't tell a stressed customer "call back when
  you find your number." We open the claim and chase the policy match later.
- An agent files for a client and keys the loss details but not the policy number, because they've
  got it in their own system and figure we'll link it.

So for more than a quarter of what comes in, there is **nothing clean to automatically match on**. No
policy number means name + address + loss description + date, and those are fuzzy, inconsistent, and
sometimes flat-out wrong (misheard street name over a bad phone line, nickname vs. legal name, etc.).

## The morning reconcile (the manual part)

Every morning each adjuster spends roughly **90 minutes** working a reconciliation pass before they
really start adjusting. Dana can describe this better than I can, but roughly:

```
   NEW FNOLs overnight
          |
          v
   +---------------------+
   | Adjuster morning    |
   | reconcile (~90 min) |
   +---------------------+
          |
          v
   Sort by policyholder / address / loss date
          |
          +--> Looks like a match to an existing claim?
          |          |
          |          +--> policy number matches too? --> attach / merge, note it
          |          |
          |          +--> NO policy number / can't confirm same person?
          |                     |
          |                     v
          |            LEAVE THEM SEPARATE. Do not merge.
          |            Flag for follow-up, chase the policy match.
          |
          +--> No obvious match? --> leave as its own claim, move on
```

Across the team this manual reconciliation adds up to about **141 hours a month** — that's real
adjuster capacity going to janitorial work instead of adjusting.

## The standing rule (this one is not negotiable on the floor)

**Adjusters never merge two losses they cannot positively match to the same policyholder.** If we
can't confirm it's the same person and the same loss — policy number, or a rock-solid identity match
— the files stay separate. Full stop.

The reason is blunt: merging two *different* policyholders' losses into one claim is about the worst
thing we can do. It's a privacy breach, it's a compliance problem, and it torches customer trust. We
had exactly that happen (it's in the SOC 2 findings), and the rule got tightened after. A duplicate
we didn't catch is annoying and costs us reconcile time. A wrong merge is a genuine incident. Those
two mistakes are **not** symmetric, and everybody on the floor knows it.

So today we are deliberately conservative. When in doubt, we do NOT merge. We'd rather eat the
duplicate and reconcile it later than risk combining two customers.

## What "caught" vs "missed" looks like

- **Caught:** the reconcile pass spots the pair, policy number confirms it, adjuster attaches the
  second report to the first, photos carry over, one clean file. Good outcome — but it cost human time.
- **Missed:** the pair doesn't surface in the morning pass (different adjuster picked up each one, or
  the details were keyed differently), and we don't notice until later — sometimes not until the
  customer calls asking why they have two claim numbers. Embarrassing, and now it's a bigger cleanup.

## What I'd want a system to help with

Honestly, catching the obvious ones — same policy number, same loss date, clearly the same person —
so the team stops burning the morning on the easy matches. The hard 28%-with-no-policy-number cases
are exactly where we're most careful today, and I don't fully know what the right answer is there.
That's a discovery conversation. I just don't want a system that guesses on those and creates the
very incident we spent last year cleaning up after.

*— Claims Ops*
