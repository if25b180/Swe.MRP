using Npgsql;
using Swe.MRP.BL.Abstractions.Repository;
using Swe.MRP.BL.Model;

namespace Swe.MRP.DL.Repository;

public class NpgsqlMediaEntryRepository(Database database) : IMediaEntryRepository
{
    private static void LinkGenres(List<string> genres, int mediaId, NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        // Skip empty and duplicate genres
        foreach (string genre in genres.Where(genre => !string.IsNullOrWhiteSpace(genre)).Distinct())
        {
            using NpgsqlCommand createGenre = new(@"
                INSERT INTO genres (name) VALUES (@n)
                ON CONFLICT (name) DO UPDATE SET name = EXCLUDED.name
                RETURNING genre_id;
            ", connection, transaction);

            createGenre.Parameters.AddWithValue("n", genre);
            int genreId = (int)createGenre.ExecuteScalar()!;
            
            using NpgsqlCommand link = new(@"
                INSERT INTO media_genres (fk_media_entry_id, fk_genre_id)
                VALUES (@m, @g)
                ON CONFLICT DO NOTHING;
            ", connection, transaction);
            
            link.Parameters.AddWithValue("m", mediaId);
            link.Parameters.AddWithValue("g", genreId);
            link.ExecuteNonQuery();
        }
    }

    public int Create(MediaEntry media)
    {
        using NpgsqlConnection connection = database.DataSource.OpenConnection();
        using NpgsqlTransaction transaction = connection.BeginTransaction();
        
        using NpgsqlCommand create = new(@"
            INSERT INTO media_entries
                (media_type, title, description, release_year, age_restriction, fk_owner_id)
            VALUES
                (@m, @t, @d, @y, @a, @o)
            RETURNING media_entry_id;
        ", connection, transaction);

        create.Parameters.AddWithValue("m", media.MediaType);
        create.Parameters.AddWithValue("t", media.Title ?? "");
        create.Parameters.AddWithValue("d", media.Description ?? "");
        create.Parameters.AddWithValue("y", media.ReleaseYear);
        create.Parameters.AddWithValue("a", media.AgeRestriction);
        create.Parameters.AddWithValue("o", media.OwnerId);
        
        try
        {
            int mediaId = (int)create.ExecuteScalar()!;
            media.Id = mediaId;

            LinkGenres(media.Genres, mediaId, connection, transaction);

            transaction.Commit();
            Console.WriteLine($"Media {mediaId} erstellt mit {media.Genres.Count} Genres");
            return mediaId;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }

        return -1;
    }

    public void Delete(int mediaEntryId)
    {
        using NpgsqlConnection connection = database.DataSource.OpenConnection();

        using NpgsqlCommand delete = new(@"
            DELETE FROM media_entries
            WHERE media_entry_id = @id;
        ", connection);

        delete.Parameters.AddWithValue("id", mediaEntryId);
        int affected = delete.ExecuteNonQuery();
        Console.WriteLine($"{affected} rows beeinflusst");
    }

    private static MediaEntry? GetEntryRow(int mediaId, NpgsqlConnection connection)
    {
        using NpgsqlCommand get = new(@"
            SELECT media_entry_id, media_type::text, title, description, release_year, age_restriction, fk_owner_id
            FROM media_entries
            WHERE media_entry_id = @id;
        ", connection);
        get.Parameters.AddWithValue("id", mediaId);
        using NpgsqlDataReader reader = get.ExecuteReader();

        if (!reader.Read()) return null;

        return new MediaEntry
        {
            Id = reader.GetInt32(0),
            MediaType = Enum.Parse<MediaEntryType>(reader.GetString(1), ignoreCase: true),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? "" : reader.GetString(3),
            ReleaseYear = reader.GetInt32(4),
            AgeRestriction = reader.GetInt32(5),
            OwnerId = reader.GetInt32(6)
        };
    }

    private static List<string> GetGenres(int mediaId, NpgsqlConnection connection)
    {
        using NpgsqlCommand getGenres = new(@"
            SELECT g.name
            FROM media_genres mg
            JOIN genres g ON g.genre_id = mg.fk_genre_id
            WHERE mg.fk_media_entry_id = @id
            ORDER BY g.name;
        ", connection);
        getGenres.Parameters.AddWithValue("id", mediaId);

        List<string> genres = [];
        using NpgsqlDataReader reader = getGenres.ExecuteReader();
        while (reader.Read()) genres.Add(reader.GetString(0));

        return genres;
    }

    public MediaEntry? GetById(int mediaId)
    {
        using NpgsqlConnection connection = database.DataSource.OpenConnection();

        MediaEntry? entry = GetEntryRow(mediaId, connection);
        if (entry == null) return null;

        entry.Genres = GetGenres(mediaId, connection);

        return entry;
    }

    public void Update(int toUpdateId, MediaEntry mediaEdit)
    {
        using NpgsqlConnection connection = database.DataSource.OpenConnection();
        using NpgsqlTransaction transaction = connection.BeginTransaction();

        using NpgsqlCommand update = new(@"
            UPDATE media_entries
            SET media_type = @m,
                title = @t,
                description = @d,
                release_year = @y,
                age_restriction = @a
            WHERE media_entry_id = @id;
        ", connection, transaction);

        update.Parameters.AddWithValue("id", toUpdateId);
        update.Parameters.AddWithValue("m", mediaEdit.MediaType);
        update.Parameters.AddWithValue("t", mediaEdit.Title ?? "");
        update.Parameters.AddWithValue("d", mediaEdit.Description ?? "");
        update.Parameters.AddWithValue("y", mediaEdit.ReleaseYear);
        update.Parameters.AddWithValue("a", mediaEdit.AgeRestriction);

        int affected = update.ExecuteNonQuery();

        // Replace all genre links with the new ones
        using NpgsqlCommand unlinkGenres = new(@"
            DELETE FROM media_genres
            WHERE fk_media_entry_id = @id;
        ", connection, transaction);

        unlinkGenres.Parameters.AddWithValue("id", toUpdateId);
        unlinkGenres.ExecuteNonQuery();

        LinkGenres(mediaEdit.Genres, toUpdateId, connection, transaction);

        transaction.Commit();
        Console.WriteLine($"{affected} rows beeinflusst, {mediaEdit.Genres.Count} Genres verknüpft");
    }
}
