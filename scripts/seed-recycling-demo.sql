BEGIN;

INSERT INTO "Intakes"
    ("Id", "StoreId", "CreatedBy", "IntakeNumber", "CreatedAt")
SELECT
    '70000000-0000-0000-0000-000000000001',
    u."StoreId",
    u."Id",
    'IN-DECAFB000001',
    NOW() - INTERVAL '65 days'
FROM "AspNetUsers" u
WHERE u."Email" = 'staff.nord@kappahl.example'
  AND u."StoreId" IS NOT NULL
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO "Garments"
    ("Id", "IntakeId", "CategoryId", "PriceRuleId",
     "GarmentNumber", "Brand", "Size", "Condition",
     "OriginalSuggestedPrice", "CurrentPrice",
     "Status", "RegisteredAt")
SELECT
    '70000000-0000-0000-0000-000000000002',
    i."Id",
    p."CategoryId",
    p."Id",
    'SH-DECAFB000001',
    'Kappahl',
    'M',
    'B',
    ROUND(p."BasePrice" * p."FactorB"),
    ROUND(p."BasePrice" * p."FactorB"),
    'Available',
    i."CreatedAt"
FROM "Intakes" i
CROSS JOIN LATERAL (
    SELECT *
    FROM "PriceRules"
    WHERE "CategoryId" = '20000000-0000-0000-0000-000000000002'
      AND "EffectiveFrom" <= i."CreatedAt"
    ORDER BY "EffectiveFrom" DESC
    LIMIT 1
) p
WHERE i."Id" = '70000000-0000-0000-0000-000000000001'
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO "AuditLogs"
    ("Id", "UserId", "GarmentId", "EntityType",
     "EntityId", "Action", "NewValue", "CreatedAt")
SELECT
    '70000000-0000-0000-0000-000000000003',
    i."CreatedBy",
    g."Id",
    'Garment',
    g."Id",
    'Registered',
    to_jsonb(g)::text,
    g."RegisteredAt"
FROM "Garments" g
JOIN "Intakes" i ON i."Id" = g."IntakeId"
WHERE g."Id" = '70000000-0000-0000-0000-000000000002'
ON CONFLICT ("Id") DO NOTHING;

COMMIT;

SELECT "GarmentNumber", "Status", "RegisteredAt"
FROM "Garments"
WHERE "GarmentNumber" = 'SH-DECAFB000001';
