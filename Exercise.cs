using System;

public class Exercise
{
	public string Name { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public double WeightKg { get; set; }
    public double BodyKg {get; set;}
    public int Id {get; set;}
    public int WorkoutId { get; set; }
    public Workout Workout { get; set; }
    
    public Exercise() { }
    public Exercise (string name, int sets, int reps, double weightKg, double bodyKg = 0)
    {
        if (sets <= 0)
        {
            throw new ArgumentException("Sets must be greater than zero"); 
        }
        if (reps <= 0)
        {
            throw new ArgumentException("Reps must be greater than zero");
        }
        if (weightKg < 0)
        {
            throw new ArgumentException("Weights must be greater than zero");
        }
        if (bodyKg < 0)
        {
            throw new ArgumentException("Body weights must be greater than you body weight that includes more resistance");
        }

        Name = name;
        Sets = sets;
        Reps = reps;
        WeightKg = weightKg;
        BodyKg = bodyKg;
    }
    public double CalculateVolume()
    {
        if(WeightKg != 0)
        {
        return Sets * Reps * WeightKg;
        }
        else
        {
            return Sets * Reps * BodyKg;
        }
    }

    public override string ToString()
    {
        return $"{Name}: {Sets}x{Reps} @ {WeightKg}kg";
    }

}
