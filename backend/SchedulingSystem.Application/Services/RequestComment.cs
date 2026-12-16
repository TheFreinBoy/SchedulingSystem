using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

/// <summary>Коментарі працівника та адміністратора до запитів.</summary>
internal static class RequestComment
{
    public static string? Normalize(string? comment)
    {
        comment = comment?.Trim();
        if (comment?.Length > FieldLengths.AbsenceComment)
            throw new DomainValidationException($"Коментар не може бути довшим за {FieldLengths.AbsenceComment} символів.");

        return string.IsNullOrEmpty(comment) ? null : comment;
    }
}
