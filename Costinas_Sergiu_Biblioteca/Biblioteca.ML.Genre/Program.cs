using Microsoft.ML;
using Microsoft.ML.Data;

var ml = new MLContext(seed: 1);
IDataView data = ml.Data.LoadFromTextFile<BookText>("book-descriptions.csv",
    hasHeader: true, separatorChar: ',', allowQuoting: true);

string experiment = args.Length > 0 ? args[0].ToUpperInvariant() : "E1";
float testFraction = experiment == "E4" ? 0.9f : 0.2f;
var split = ml.Data.TrainTestSplit(data, testFraction: testFraction);
IEstimator<ITransformer> pipeline = ml.Transforms.Conversion.MapValueToKey("Label", nameof(BookText.Genre));
if (experiment != "E3")
    pipeline = pipeline.Append(ml.Transforms.Text.FeaturizeText("Features", nameof(BookText.Description)));
IEstimator<ITransformer> trainer = experiment == "E2"
    ? ml.MulticlassClassification.Trainers.LbfgsMaximumEntropy("Label", "Features")
    : ml.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label", "Features");
var fullPipeline = pipeline.Append(trainer)
    .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

var model = fullPipeline.Fit(split.TrainSet);
var evaluationData = experiment == "E5" ? split.TrainSet : split.TestSet;
var metrics = ml.MulticlassClassification.Evaluate(model.Transform(evaluationData));
Console.WriteLine($"{experiment} | MicroAccuracy: {metrics.MicroAccuracy:P1}");
Console.WriteLine($"MacroAccuracy: {metrics.MacroAccuracy:P1}");
Console.WriteLine(metrics.ConfusionMatrix.GetFormattedConfusionTable());
if (experiment == "E1")
    ml.Model.Save(model, data.Schema, Path.Combine(AppContext.BaseDirectory, "GenreClassifier.zip"));

public class BookText
{
    [LoadColumn(0)] public string Description { get; set; } = "";
    [LoadColumn(1)] public string Genre { get; set; } = "";
}

public class GenrePrediction
{
    [ColumnName("PredictedLabel")] public string Genre { get; set; } = "";
    public float[] Score { get; set; } = [];
}
