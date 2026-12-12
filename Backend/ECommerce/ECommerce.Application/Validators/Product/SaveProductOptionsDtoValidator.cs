using ECommerce.Application.Constants;
using ECommerce.Application.DTOs.Product;
using FluentValidation;

namespace ECommerce.Application.Validators.Product;

public class SaveProductOptionsDtoValidator : AbstractValidator<SaveProductOptionsDto>
{
    private static readonly StringComparer Cmp = StringComparer.OrdinalIgnoreCase;

    public SaveProductOptionsDtoValidator()
    {
        RuleFor(d => d).Custom((dto, ctx) =>
        {
            var failed = false;
            void Fail(string message) { ctx.AddFailure(message); failed = true; }

            var options = dto.Options ?? new();
            var variants = dto.Variants ?? new();

            if (options.Count > ProductOptionRules.MaxOptions)
            {
                Fail($"الحد الأقصى {ProductOptionRules.MaxOptions} خيارات للمنتج");
                return;
            }

            // بدون خيارات = إلغاء الخيارات كلها، فمينفعش يكون في تركيبات
            if (options.Count == 0)
            {
                if (variants.Count > 0) Fail("أضف خيارًا واحدًا على الأقل قبل إضافة التركيبات");
                return;
            }

            // ----- الخيارات والقيم -----
            var names = new HashSet<string>(Cmp);
            var valueSets = new List<HashSet<string>>();

            foreach (var option in options)
            {
                var name = (option.Name ?? string.Empty).Trim();

                if (name.Length == 0) Fail("اسم الخيار مطلوب");
                else if (name.Length > ProductOptionRules.MaxTextLength) Fail($"اسم الخيار «{name}» طويل جدًا");
                else if (!names.Add(name)) Fail($"الخيار «{name}» مكرر");

                var values = option.Values ?? new();
                var set = new HashSet<string>(Cmp);

                if (values.Count == 0) Fail($"أضف قيمة واحدة على الأقل للخيار «{name}»");
                if (values.Count > ProductOptionRules.MaxValuesPerOption)
                    Fail($"الحد الأقصى {ProductOptionRules.MaxValuesPerOption} قيم للخيار «{name}»");

                foreach (var value in values)
                {
                    var text = (value.Value ?? string.Empty).Trim();

                    if (text.Length == 0) Fail($"توجد قيمة فارغة في الخيار «{name}»");
                    else if (text.Length > ProductOptionRules.MaxTextLength) Fail($"القيمة «{text}» طويلة جدًا");
                    else if (!set.Add(text)) Fail($"القيمة «{text}» مكررة في الخيار «{name}»");
                }

                valueSets.Add(set);
            }

            if (failed) return;

            // ----- التركيبات -----
            if (variants.Count == 0) Fail("أضف تركيبة واحدة على الأقل");
            if (variants.Count > ProductOptionRules.MaxVariants)
                Fail($"الحد الأقصى {ProductOptionRules.MaxVariants} تركيبة للمنتج");

            if (failed) return;

            var seen = new HashSet<string>(Cmp);
            var used = valueSets.Select(_ => new HashSet<string>(Cmp)).ToList();

            foreach (var variant in variants)
            {
                var v1 = (variant.Value1 ?? string.Empty).Trim();
                var v2 = (variant.Value2 ?? string.Empty).Trim();

                if (!valueSets[0].Contains(v1)) Fail($"التركيبة تحتوي على قيمة غير موجودة: «{v1}»");
                else used[0].Add(v1);

                if (options.Count == 2)
                {
                    if (!valueSets[1].Contains(v2)) Fail($"التركيبة تحتوي على قيمة غير موجودة: «{v2}»");
                    else used[1].Add(v2);
                }
                else if (v2.Length > 0)
                {
                    Fail("المنتج له خيار واحد فقط، فلا يوجد قيمة ثانية في التركيبة");
                }

                if (variant.StockQuantity < 0 || variant.StockQuantity > StockRules.MaxStock)
                    Fail("الكمية يجب أن تكون بين 0 و 1,000,000");

                if (!seen.Add($"{v1}\u0001{v2}")) Fail($"التركيبة «{v1} {v2}» مكررة".Replace("  ", " "));
            }

            if (failed) return;

            // كل قيمة لازم تكون داخلة في تركيبة، وإلا العميل هيختارها ومش هيلاقي مخزون
            for (var i = 0; i < options.Count; i++)
                foreach (var text in valueSets[i].Where(v => !used[i].Contains(v)))
                    Fail($"القيمة «{text}» غير مستخدمة في أي تركيبة، أضف لها تركيبة أو احذفها");
        });
    }
}