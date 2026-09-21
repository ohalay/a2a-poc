# History of A2A improvements

Annotated payloads from a single real request — *"Is winter coat stock aligned with the active
catalog?"* — walking the pre-LLM tool-selection path end to end: what the orchestrator asks TypeSafe,
what comes back, and how the surviving skills change the tool definition the local LLM actually sees.
Code lives in `src/Orchestrator/Jev/`; configuration is documented under
[AGENTS.md → Tool selection configuration](../AGENTS.md).

## 1. TypeSafe request

Built by `TypeSafeToolSelector.BuildRequest` and sent as one `POST /v1/systemone`. Every skill
advertised by every discovered agent becomes one `score` question, keyed by its sanitized skill name.
The `skill` text is the rubric assembled by `ToolCatalog` (agent name + skill name + description +
tags), and `state` carries the latest user message plus the last `HistoryTurns` (default 4) turns.

Each question has exactly **two** criteria, which is what makes the returned score a 0..1 relevance
probability comparable against `RelevanceThreshold` — a third level would silently rescale it.

```JSON
{
    "state": {
      "latest_user_message": "Is winter coat stock aligned with the active catalog?",
      "conversation": []
    },
    "model": "jev-latest",
    "questions": {
      "GetProduct": {
        "type": "score",
        "instructions": {
          "question": "How relevant is this skill to answering the user's latest request?",
          "skill": "AssortmentSpecialist: GetProduct — Look up a product's SKU, category, active status, and store coverage by name. (topics: catalog, assortment, product)"
        },
        "criteria": [
          "Not needed; the request can be answered fully without this skill.",
          "Needed; the request (or part of it) requires this skill."
        ]
      },
      "GetActiveCatalog": {
        "type": "score",
        "instructions": {
          "question": "How relevant is this skill to answering the user's latest request?",
          "skill": "AssortmentSpecialist: GetActiveCatalog — List all products currently active in the store assortment. (topics: catalog, assortment)"
        },
        "criteria": [
          "Not needed; the request can be answered fully without this skill.",
          "Needed; the request (or part of it) requires this skill."
        ]
      },
      "GetStock": {
        "type": "score",
        "instructions": {
          "question": "How relevant is this skill to answering the user's latest request?",
          "skill": "SupplyChainAnalyst: GetStock — Get warehouse on-hand, in-transit, and weekly velocity for a product. (topics: warehouse, stock, dwh)"
        },
        "criteria": [
          "Not needed; the request can be answered fully without this skill.",
          "Needed; the request (or part of it) requires this skill."
        ]
      },
      "GetShipments": {
        "type": "score",
        "instructions": {
          "question": "How relevant is this skill to answering the user's latest request?",
          "skill": "SupplyChainAnalyst: GetShipments — List inbound shipments and delivery status, optionally filtered by product. (topics: logistics, shipments)"
        },
        "criteria": [
          "Not needed; the request can be answered fully without this skill.",
          "Needed; the request (or part of it) requires this skill."
        ]
      }
    }
  }
```

## 2. TypeSafe response (app endpoint)

This is the `POST /api/tools/select` preview shape rather than the raw TypeSafe body — it returns the
orchestrator's *interpretation*: the decision `source` (`typesafe` / `fallback` / `all`), every
per-skill score, the skills kept per agent, and the full catalog with the rubrics used for scoring.

With the default `0.6` threshold, `GetShipments` (0.44) falls away while the other three survive, so
both agents stay exposed — but `SupplyChainAnalyst` is now described by `GetStock` alone. `source:
"typesafe"` confirms scoring actually decided this; `fallback` would mean nothing cleared the
threshold (or the call failed) and every agent was exposed instead.

```JSON
{
  "source": "typesafe",
  "scores": {
    "GetProduct": 0.99,
    "GetActiveCatalog": 1,
    "GetStock": 0.98,
    "GetShipments": 0.44
  },
  "selectedSkills": {
    "AssortmentSpecialist": [
      "GetProduct",
      "GetActiveCatalog"
    ],
    "SupplyChainAnalyst": [
      "GetStock"
    ]
  },
  "skills": [
    {
      "agent": "AssortmentSpecialist",
      "name": "GetProduct",
      "description": "AssortmentSpecialist: GetProduct — Look up a product's SKU, category, active status, and store coverage by name. (topics: catalog, assortment, product)"
    },
    {
      "agent": "AssortmentSpecialist",
      "name": "GetActiveCatalog",
      "description": "AssortmentSpecialist: GetActiveCatalog — List all products currently active in the store assortment. (topics: catalog, assortment)"
    },
    {
      "agent": "SupplyChainAnalyst",
      "name": "GetStock",
      "description": "SupplyChainAnalyst: GetStock — Get warehouse on-hand, in-transit, and weekly velocity for a product. (topics: warehouse, stock, dwh)"
    },
    {
      "agent": "SupplyChainAnalyst",
      "name": "GetShipments",
      "description": "SupplyChainAnalyst: GetShipments — List inbound shipments and delivery status, optionally filtered by product. (topics: logistics, shipments)"
    }
  ]
}
```

## 3. Agent as a tool

What the local tool-calling LLM actually receives for each surviving agent — this description is the
only text it routes on, so narrowing it is the point of the whole exercise.
`OrchestrationService.BuildToolDescription` emits one of two shapes.

- Option 1 — TypeSafe enabled and it selected skills (narrowed description)

  Only the kept skills, with their descriptions, so the model isn't tempted by capabilities that
  scored as irrelevant. (This snippet comes from a run where only `GetActiveCatalog` survived; with
  the scores in §2 the description would list `GetProduct` too.)

```JSON
{
  "type": "function",
  "function": {
    "name": "AssortmentSpecialist",
    "description": "Ask the AssortmentSpecialist specialist. Relevant capabilities: GetActiveCatalog: List all products currently active in the store assortment.",
    "parameters": {
      "type": "object",
      "properties": {
        "request": {
          "type": "string",
          "description": "The full natural-language question or task to send to this agent"
        }
      },
      "required": ["request"]
    }
  }
}
```

- Option 2 — TypeSafe disabled / fallback / no match (full card description + all skills)

  The pre-TypeSafe behavior, and the deliberate degradation path: no API key, a failed scoring call,
  nothing above the threshold, or an agent whose card advertises no skills at all (which cannot be
  scored, so it is always exposed rather than dropped).

```JSON
{
  "type": "function",
  "function": {
    "name": "AssortmentSpecialist",
    "description": "Ask the AssortmentSpecialist specialist. Handles shop inventories, product categorizations, catalogs, and store assortments across all shops. Skills: GetProduct, GetActiveCatalog.",
    "parameters": {
      "type": "object",
      "properties": {
        "request": {
          "type": "string",
          "description": "The full natural-language question or task to send to this agent"
        }
      },
      "required": ["request"]
    }
  }
}
```
