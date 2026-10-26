using FluentValidation;

namespace AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;

public class ReceiveMeasurementsCommandValidator
    : AbstractValidator<ReceiveMeasurementsCommand>
{
    public ReceiveMeasurementsCommandValidator()
    {
        RuleFor(x => x.SurveyId)
            .NotEmpty()
            .WithMessage("O ID do levantamento não pode ser vazio.");

        RuleFor(x => x.Measurements)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("A lista de medições é obrigatória.")
            .NotEmpty()
            .WithMessage("A lista de medições não pode estar vazia.")
            .Must(measurements => measurements.Count <= 1000)
            .WithMessage("A lista deve conter no máximo 1.000 medições.");

        RuleForEach(x => x.Measurements)
            .ChildRules(measurement =>
            {
                measurement.RuleFor(m => m.Id)
                    .NotEmpty()
                    .WithMessage("O ID da medição não pode ser vazio.");

                measurement.RuleFor(m => m.Latitude)
                    .Must(double.IsFinite)
                    .WithMessage("A latitude deve ser um número finito.")
                    .InclusiveBetween(-90, 90)
                    .WithMessage("A latitude deve estar entre -90 e 90.");

                measurement.RuleFor(m => m.Longitude)
                    .Must(double.IsFinite)
                    .WithMessage("A longitude deve ser um número finito.")
                    .InclusiveBetween(-180, 180)
                    .WithMessage("A longitude deve estar entre -180 e 180.");

                measurement.RuleFor(m => m.DepthMeters)
                    .Must(double.IsFinite)
                    .WithMessage("A profundidade deve ser um número finito.")
                    .GreaterThanOrEqualTo(0)
                    .WithMessage("A profundidade não pode ser negativa.");

                measurement.RuleFor(m => m.TemperatureC)
                    .Must(temperature =>
                        !temperature.HasValue ||
                        double.IsFinite(temperature.Value))
                    .WithMessage("A temperatura deve ser um número finito quando informada.");

                measurement.RuleFor(m => m.TurbidityNtu)
                    .Must(turbidity =>
                        !turbidity.HasValue ||
                        (double.IsFinite(turbidity.Value) &&
                         turbidity.Value >= 0))
                    .WithMessage("A turbidez deve ser finita e não negativa quando informada.");

                measurement.RuleFor(m => m.MeasuredAt)
                    .Must(date => date != default(DateTimeOffset))
                    .WithMessage("A data da medição deve ser informada.");
            })
            .When(x => x.Measurements is not null);
    }
}