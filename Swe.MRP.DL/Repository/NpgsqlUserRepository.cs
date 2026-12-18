using Npgsql;
using Swe.MRP.BL;
using Swe.MRP.BL.Abstractions.Repository;
using Swe.MRP.BL.Model;


namespace Swe.MRP.DL.Repository;

public class NpgsqlUserRepository(Database database) : IUserRepository
{
    public void Register(User user)
    {
        using NpgsqlConnection connection = database.DataSource.OpenConnection();
        
        using NpgsqlCommand register = new(@"
            INSERT INTO users (username, password)
            VALUES (@u, @p)
            ON CONFLICT (username) DO NOTHING;
        ", connection);

        register.Parameters.AddWithValue("u", user.Name);
        register.Parameters.AddWithValue("p", user.Password);
        
        int affected = register.ExecuteNonQuery();
        Console.WriteLine($"{affected} rows beeinflusst");
    }

    // Returns login token or null (if login unsuccessful)
    public string? Login(User user)
    {
        using NpgsqlConnection connection = database.DataSource.OpenConnection();
        
        using NpgsqlCommand login = new(@"
            SELECT password FROM users WHERE username = @u
        ", connection);

        login.Parameters.AddWithValue("u", user.Name);
        
        using NpgsqlDataReader reader = login.ExecuteReader();
        if (!reader.Read()) return null; // No user with this username exists

        string? password = reader["password"]?.ToString();
        if (password != user.Password) return null; // Wrong password

        return Authentication.CreateToken(user);
    }

    public void Remove(int id)
    {
        throw new NotImplementedException();
    }

    // Returns user or null (if no user with this username exists)
    public User? GetByName(string name)
    {
        using NpgsqlConnection connection = database.DataSource.OpenConnection();

        using NpgsqlCommand getByName = new(@"
            SELECT user_id, username, password FROM users WHERE username = @u
        ", connection);

        getByName.Parameters.AddWithValue("u", name);

        using NpgsqlDataReader reader = getByName.ExecuteReader();
        if (!reader.Read()) return null; // No user with this username exists

        return new User
        {
            Id = reader.GetInt32(reader.GetOrdinal("user_id")),
            Name = reader["username"]?.ToString() ?? "",
            Password = reader["password"]?.ToString() ?? ""
        };
    }
}
