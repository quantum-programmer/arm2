using ARM.Models;
using ARM.Services;
using Npgsql;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace ConsoleDB.Repository
{
    public class TaskRepository
    {
        private readonly PostgresDBService _dbService;
        private readonly DbContext _dbContext;

        public TaskRepository(PostgresDBService dbService)
        {
            _dbService = dbService;
            _dbContext = new DbContext(_dbService); 
        
        }

        public async Task<List<TaskModel>> GetTasksAsync()
        {
            const string sql = @"SELECT ""Job64"",""RecTime"",""Doc"",""Product"",""Direction"",""Machine"",""Tank"",""Driver"",""DocV"",""DocW"",""DocD"",""State"",""Receipt""
                               FROM ""JobsN"" ORDER BY ""RecTime"" DESC LIMIT 100";

            await using var reader = await _dbContext.ExecuteReaderAsync(sql);
            return await ReadTasks(reader);
        }

        public async Task<TaskModel?> GetTaskByIdAsync(int job64)
        {
            const string sql = @"SELECT ""Job64"",""RecTime"",""Doc"",""Product"",""Direction"",""Machine"",""Tank"",""Driver"",""DocV"",""DocW"",""DocD"",""State"",""Receipt""
                               FROM ""JobsN"" WHERE ""Job64"" = @Job64";

            await using var reader = await _dbContext.ExecuteReaderAsync(sql, new NpgsqlParameter("@Job64", job64));
            var tasks = await ReadTasks(reader);
            return tasks.FirstOrDefault();
        }

        private static async Task<List<TaskModel>> ReadTasks(NpgsqlDataReader reader)
        {
            var tasks = new List<TaskModel>();

            while (await reader.ReadAsync())
            {
                // Проверяем только обязательные поля
                if (reader.IsDBNull("Job64") || reader.IsDBNull("RecTime"))
                    continue;

                tasks.Add(new TaskModel
                {
                    Job64 = reader.GetInt32("Job64"),                     // было GetInt32, должно быть GetInt64
                    Time = reader.GetDateTime("RecTime").ToString("yyyy-MM-dd HH:mm:ss"),
                    TDoc = reader["Doc"] as string ?? "",
                    Product = reader.GetInt16("Product").ToString(),      // правильно - smallint
                    FlowDirection = reader.GetInt16("Direction").ToString(), // правильно - smallint
                    Car = reader["Machine"] as string ?? "",

                    // Для Tank (может быть NULL)
                    Tank = reader.IsDBNull(reader.GetOrdinal("Tank"))
                        ? ""
                        : reader.GetInt16("Tank").ToString(),

                    CarDriver = reader["Driver"] as string ?? "",

                    // Для DocV, DocW, DocD (numeric, но вы хотите как целые)
                    SetTotal_V = reader.IsDBNull(reader.GetOrdinal("DocV"))
                        ? ""
                        : ((int)reader.GetDecimal("DocV")).ToString(),    // numeric -> GetDecimal

                    Fact_V = reader.IsDBNull(reader.GetOrdinal("DocW"))
                        ? ""
                        : ((int)reader.GetDecimal("DocW")).ToString(),    // numeric -> GetDecimal

                    SetTotal_M = reader.IsDBNull(reader.GetOrdinal("DocD"))
                        ? ""
                        : ((int)reader.GetDecimal("DocD")).ToString(),    // numeric -> GetDecimal

                    // Для State (smallint)
                    Fact_M = reader.IsDBNull(reader.GetOrdinal("State"))
                        ? ""
                        : reader.GetInt16("State").ToString(),

                    // Для Receipt (integer)
                    SetDensity = reader.IsDBNull(reader.GetOrdinal("Receipt"))
                        ? ""
                        : reader.GetInt32("Receipt").ToString()                    
                });
            }

            return tasks;
        }
    }
}
