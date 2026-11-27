using FluentValidation;
using Udemy.WebUI.Models.Orders;

namespace Udemy.WebUI.Validators;

public class CheckoutInfoInputValidator : AbstractValidator<CheckoutInfoInput>
{
    public CheckoutInfoInputValidator()
    {
        RuleFor(x => x.Province)
            .NotEmpty().WithMessage("İl alanı zorunludur.")
            .MaximumLength(50).WithMessage("İl en fazla 50 karakter olabilir.");

        RuleFor(x => x.District)
            .NotEmpty().WithMessage("İlçe alanı zorunludur.")
            .MaximumLength(50).WithMessage("İlçe en fazla 50 karakter olabilir.");

        RuleFor(x => x.Street)
            .NotEmpty().WithMessage("Cadde/Sokak alanı zorunludur.")
            .MaximumLength(100).WithMessage("Cadde/Sokak en fazla 100 karakter olabilir.");

        RuleFor(x => x.Line)
            .NotEmpty().WithMessage("Adres detayı zorunludur.")
            .MaximumLength(250).WithMessage("Adres detayı en fazla 250 karakter olabilir.");

        RuleFor(x => x.ZipCode)
            .NotEmpty().WithMessage("Posta kodu zorunludur.")
            .Matches(@"^\d{5}$").WithMessage("Posta kodu 5 haneli rakam olmalıdır.");

        RuleFor(x => x.CardName)
            .NotEmpty().WithMessage("Kart üzerindeki isim soyisim zorunludur.")
            .MinimumLength(3).WithMessage("Kart üzerindeki isim en az 3 karakter olmalıdır.");

        RuleFor(x => x.CardNumber)
            .NotEmpty().WithMessage("Kart numarası zorunludur.")
            .Matches(@"^\d{16}$").WithMessage("Kart numarası 16 haneli rakam olmalıdır.");

        RuleFor(x => x.ExpireMonth)
            .NotEmpty().WithMessage("Son kullanma ayı zorunludur.")
            .Matches(@"^(0[1-9]|1[0-2])$").WithMessage("Geçerli bir ay seçiniz.");

        RuleFor(x => x.ExpireYear)
            .NotEmpty().WithMessage("Son kullanma yılı zorunludur.")
            .Matches(@"^\d{2}$").WithMessage("Geçerli bir yıl seçiniz.");

        RuleFor(x => x)
            .Must(x =>
            {
                if (!int.TryParse(x.ExpireMonth, out var m) || !int.TryParse(x.ExpireYear, out var y))
                    return true;
                var now = DateTime.UtcNow;
                var fullYear = 2000 + y;
                return fullYear > now.Year || (fullYear == now.Year && m >= now.Month);
            })
            .WithName("ExpireYear")
            .WithMessage("Kartınızın son kullanma tarihi geçmiş görünüyor.");

        RuleFor(x => x.CVV)
            .NotEmpty().WithMessage("CVV/CVC zorunludur.")
            .Matches(@"^\d{3}$").WithMessage("CVV tam olarak 3 haneli olmalıdır.");
    }
}
