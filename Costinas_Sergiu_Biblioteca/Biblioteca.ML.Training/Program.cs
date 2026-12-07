using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

var ml = new MLContext(seed: 1);
IDataView data = ml.Data.LoadFromTextFile<BookRating>(
    "book-ratings.csv", hasHeader: true, separatorChar: ',');
var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);

int iterations = args.Length > 0 ? int.Parse(args[0]) : 20;
int rank = args.Length > 1 ? int.Parse(args[1]) : 16;
var options = new MatrixFactorizationTrainer.Options
{
    MatrixColumnIndexColumnName = "UserKey",
    MatrixRowIndexColumnName = "BookKey",
    LabelColumnName = "Label",
    NumberOfIterations = iterations,
    ApproximationRank = rank
};
var pipeline = ml.Transforms.Conversion.MapValueToKey("UserKey", "UserId")
    .Append(ml.Transforms.Conversion.MapValueToKey("BookKey", "BookId"))
    .Append(ml.Recommendation().Trainers.MatrixFactorization(options));

ITransformer model = pipeline.Fit(split.TrainSet);
var metrics = ml.Regression.Evaluate(model.Transform(split.TestSet));
Console.WriteLine($"Iterations={iterations}, Rank={rank}");
Console.WriteLine($"RMSE = {metrics.RootMeanSquaredError:0.00}");
Console.WriteLine($"R²   = {metrics.RSquared:0.00}");
ml.Model.Save(model, data.Schema, Path.Combine(AppContext.BaseDirectory, "BookRecommender.zip"));

public class BookRating
{
    [LoadColumn(0)] public float UserId { get; set; }
    [LoadColumn(1)] public float BookId { get; set; }
    [LoadColumn(2), ColumnName("Label")] public float Rating { get; set; }
}

public class BookRatingPrediction
{
    public float Score { get; set; }
}
