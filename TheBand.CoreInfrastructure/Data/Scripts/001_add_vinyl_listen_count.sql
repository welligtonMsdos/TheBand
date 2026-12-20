BEGIN;

ALTER TABLE "Vinyl"
    ADD COLUMN IF NOT EXISTS "ListenCount" bigint NOT NULL DEFAULT 0 CHECK ("ListenCount" >= 0);

CREATE INDEX IF NOT EXISTS "IX_Vinyl_UserId_ListenCount_Guid"
    ON "Vinyl" ("UserId", "ListenCount" DESC, "Guid")
    WHERE "Active" = TRUE AND "ListenCount" > 0;

COMMIT;
