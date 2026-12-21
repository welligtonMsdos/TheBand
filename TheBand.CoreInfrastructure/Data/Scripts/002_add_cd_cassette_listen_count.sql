BEGIN;

ALTER TABLE "CD"
    ADD COLUMN IF NOT EXISTS "ListenCount" bigint NOT NULL DEFAULT 0 CHECK ("ListenCount" >= 0);

ALTER TABLE "Cassette"
    ADD COLUMN IF NOT EXISTS "ListenCount" bigint NOT NULL DEFAULT 0 CHECK ("ListenCount" >= 0);

CREATE INDEX IF NOT EXISTS "IX_CD_UserId_ListenCount_Guid"
    ON "CD" ("UserId", "ListenCount" DESC, "Guid")
    WHERE "Active" = TRUE AND "ListenCount" > 0;

CREATE INDEX IF NOT EXISTS "IX_Cassette_UserId_ListenCount_Guid"
    ON "Cassette" ("UserId", "ListenCount" DESC, "Guid")
    WHERE "Active" = TRUE AND "ListenCount" > 0;

COMMIT;
