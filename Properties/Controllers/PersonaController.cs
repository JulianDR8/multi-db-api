using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Npgsql;
using MongoDB.Driver;
using MongoDB.Bson;

[ApiController]
[Route("api/[controller]")]
public class PersonaController : ControllerBase
{
    private readonly IConfiguration _config;

    public PersonaController(IConfiguration config)
    {
        _config = config;
    }

    [HttpGet("{id}")]
    public IActionResult ObtenerPersona(int id)
    {
        string nombre = "";
        decimal saldo = 0;
        decimal deuda = 0;
        string categoria = "Sin ahorro";
        decimal monto = 0;

        // MYSQL
        using (var conn = new MySqlConnection(_config.GetConnectionString("MySQL")))
        {
            conn.Open();
            var cmd = new MySqlCommand("SELECT username FROM users WHERE id = @id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            var result = cmd.ExecuteScalar();
            if (result != null) nombre = result.ToString();
        }

        // POSTGRES
        using (var conn = new NpgsqlConnection(_config.GetConnectionString("Postgres")))
        {
            conn.Open();

            var cmdSaldo = new NpgsqlCommand("SELECT COALESCE(SUM(amount),0) FROM transactions WHERE user_id = @id", conn);
            cmdSaldo.Parameters.AddWithValue("@id", id);
            saldo = Convert.ToDecimal(cmdSaldo.ExecuteScalar());

            var cmdDeuda = new NpgsqlCommand("SELECT COALESCE(SUM(remaining_amount),0) FROM debts WHERE user_id = @id", conn);
            cmdDeuda.Parameters.AddWithValue("@id", id);
            deuda = Convert.ToDecimal(cmdDeuda.ExecuteScalar());
        }

        // MONGODB
        var client = new MongoClient(_config.GetConnectionString("Mongo"));
        var db = client.GetDatabase("finance_db");
        var collection = db.GetCollection<BsonDocument>("savings_goals");

        var filter = Builders<BsonDocument>.Filter.Eq("user_id", id) &
                     Builders<BsonDocument>.Filter.Eq("is_active", true);

        var doc = collection.Find(filter).FirstOrDefault();

        if (doc != null)
        {
            categoria = doc.Contains("category") ? doc["category"].ToString() : "Sin categoría";
            monto = doc.Contains("saved_amount") ? doc["saved_amount"].ToDecimal() : 0;
        }

        var resultado = new
        {
            id = id,
            nombre = nombre,
            saldo = saldo,
            deuda = deuda,
            estado_deuda = deuda > 0 ? "Tiene deuda" : "No tiene deuda",
            ahorro = new
            {
                categoria = categoria,
                monto = monto
            }
        };

        return Ok(resultado);
    }
}