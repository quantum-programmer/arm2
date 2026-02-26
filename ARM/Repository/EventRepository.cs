using ARM.Models;
using ARM.Services;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace ConsoleDB.Repository
{
    public class EventRepository
    {
        private readonly PostgresDBService _dbService;
        private readonly DbContext _dbContext;

        public EventRepository(PostgresDBService dbService)
        {
            _dbService = dbService;
            _dbContext = new DbContext(_dbService);
        }

        public async Task<List<EventModel>> GetEventsAsync()
        {
            const string sql = @"SELECT ""Event"", ""Type"", ""Post"", ""Time"", 
                                        ""Arg1"", ""Arg2"", ""Job64"", ""BegTotalW"", ""FromBUI""
                               FROM ""Events"" 
                               ORDER BY ""Time"" DESC 
                               LIMIT 100";

            await using var reader = await _dbContext.ExecuteReaderAsync(sql);
            return await ReadEvents(reader);
        }

        public async Task<EventModel?> GetEventByIdAsync(int eventId)
        {
            const string sql = @"SELECT ""Event"", ""Type"", ""Post"", ""Time"", 
                                        ""Arg1"", ""Arg2"", ""Job64"", ""BegTotalW"", ""FromBUI""
                               FROM ""Events"" 
                               WHERE ""Event"" = @EventId";

            await using var reader = await _dbContext.ExecuteReaderAsync(sql,
                new NpgsqlParameter("@EventId", eventId));
            var events = await ReadEvents(reader);
            return events.FirstOrDefault();
        }

        private static async Task<List<EventModel>> ReadEvents(NpgsqlDataReader reader)
        {
            var events = new List<EventModel>();

            while (await reader.ReadAsync())
            {
                if (reader.IsDBNull(reader.GetOrdinal("Event")) ||
                    reader.IsDBNull(reader.GetOrdinal("Time")))
                    continue;

                events.Add(new EventModel
                {
                    Event = reader.GetInt32("Event"),
                    Time = reader.GetDateTime("Time").ToString("yyyy-MM-dd HH:mm:ss"),

                    Type = reader.IsDBNull(reader.GetOrdinal("Type"))
                        ? ""
                        : reader.GetInt16("Type").ToString(),

                    Post = reader.IsDBNull(reader.GetOrdinal("Post"))
                        ? ""
                        : reader.GetInt16("Post").ToString(),

                    Arg1 = reader.IsDBNull(reader.GetOrdinal("Arg1"))
                        ? ""
                        : reader.GetInt32("Arg1").ToString(),

                    Arg2 = reader.IsDBNull(reader.GetOrdinal("Arg2"))
                        ? ""
                        : reader.GetInt32("Arg2").ToString(),

                    Job64 = reader.IsDBNull(reader.GetOrdinal("Job64"))
                        ? ""
                        : reader.GetInt64("Job64").ToString(),

                    BegTotalW = reader.IsDBNull(reader.GetOrdinal("BegTotalW"))
                        ? ""
                        : reader.GetDecimal("BegTotalW").ToString(),

                    FromBUI = reader.IsDBNull(reader.GetOrdinal("FromBUI"))
                        ? ""
                        : reader.GetInt16("FromBUI").ToString()
                });
            }

            return events;
        }
    }
}
