using Supabase;
using Content_Repurposing_Engine.Models;

namespace Content_Repurposing_Engine.Services
{
    public class SupabaseContentService
    {
        private readonly Client _supabase;

        public SupabaseContentService(Client supabase)
        {
            _supabase = supabase;
        }

        // SAVE NEW CONTENT
        public async Task SaveUserContentAsync(
            Guid userId,
            string inputType,
            string original,
            List<string> platforms,
            string customPrompt,
            string generatedOutput)
        {
            var record = new GeneratedContent
            {
                UserId = userId,
                InputType = inputType,
                OriginalInput = original,
                Platforms = platforms.ToArray(),
                CustomPrompt = customPrompt,
                GeneratedOutput = generatedOutput,
                CreatedAt = DateTime.UtcNow
            };

            await _supabase
                .From<GeneratedContent>()
                .Insert(record);
        }

        // GET USER HISTORY
        public async Task<List<GeneratedContent>> GetUserHistoryAsync(Guid userId)
        {
            var result = await _supabase
                .From<GeneratedContent>()
                .Where(x => x.UserId == userId)
                .Order(x => x.CreatedAt, Supabase.Postgrest.Constants.Ordering.Descending)
                .Get();

            return result.Models;
        }

        // GET SINGLE ITEM (FOR EDIT)
        public async Task<GeneratedContent?> GetSingleContentAsync(Guid id, Guid userId)
        {
            var result = await _supabase
                .From<GeneratedContent>()
                .Where(x => x.Id == id && x.UserId == userId)
                .Get();

            return result.Models.FirstOrDefault();
        }

        // DELETE CONTENT
        public async Task DeleteContentAsync(Guid id, Guid userId)
        {
            await _supabase
                .From<GeneratedContent>()
                .Where(x => x.Id == id && x.UserId == userId)
                .Delete();
        }

        // UPDATE CONTENT
        public async Task UpdateContentAsync(Guid id, Guid userId, string updatedOutput)
        {
            await _supabase
                .From<GeneratedContent>()
                .Where(x => x.Id == id && x.UserId == userId)
                .Set(x => x.GeneratedOutput, updatedOutput)
                .Update();
        }
    }
}
