using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Content_Repurposing_Engine.Models
{
    [Table("generated_contents")]
    public class GeneratedContent : BaseModel
    {
        [PrimaryKey("id")]
        public Guid Id { get; set; }

        [Column("user_id")]
        public Guid UserId { get; set; }

        [Column("input_type")]
        public string InputType { get; set; }

        [Column("original_input")]
        public string OriginalInput { get; set; }

        [Column("platforms")]
        public string[] Platforms { get; set; }

        [Column("custom_prompt")]
        public string CustomPrompt { get; set; }

        [Column("generated_output")]
        public string GeneratedOutput { get; set; }

        [Column("created_at")]
        public DateTime? CreatedAt { get; set; }


    }
}
