using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Quizzes.DTOs.Requests
{
    public class CreateQuestionRequest : IValidatableObject
    {
        [Required]
        [MaxLength(2000)]
        public string Text { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(MultipleChoice|TrueFalse)$")]
        public string QuestionType { get; set; } = string.Empty;

        [Range(1, 100)]
        public int Points { get; set; } = 1;

        [Range(1, int.MaxValue)]
        public int DisplayOrder { get; set; }

        [Required]
        [MinLength(2)]
        [MaxLength(6)]
        public List<CreateOptionRequest> Options { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (Options == null)
                yield break;

            if (Options.Any(o => o == null ||
                string.IsNullOrWhiteSpace(o.Text)))
            {
                yield return new ValidationResult(
                    "All options must have text.",
                    new[] { nameof(Options) });

                yield break;
            }

            if (Options.Count(o => o.IsCorrect) != 1)
            {
                yield return new ValidationResult(
                    "Exactly one option must be correct.",
                    new[] { nameof(Options) });
            }

            var uniqueOptions = Options
                .Select(o => o.Text.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (uniqueOptions.Count != Options.Count)
            {
                yield return new ValidationResult(
                    "Duplicate options are not allowed.",
                    new[] { nameof(Options) });
            }

            if (QuestionType == "TrueFalse" &&
                (Options.Count != 2 ||
                 !uniqueOptions.SetEquals(new[] { "True", "False" })))
            {
                yield return new ValidationResult(
                    "TrueFalse questions must contain True and False.",
                    new[] { nameof(Options) });
            }
        }
    }
}