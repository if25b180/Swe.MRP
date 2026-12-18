ALTER TABLE media_entries
    ADD COLUMN fk_owner_id INTEGER NOT NULL
        REFERENCES users (user_id)
        ON DELETE CASCADE;
