using System;
public class Workout
{
    public List<Exercise> Exercises {get; set;}
    private int _nextId = 1;

    public Workout()
    {
        Exercises = new List<Exercise>();
    }

    public void AddExercise(Exercise ex)
    {
       ex.Id = _nextId;
       _nextId++;
       Exercises.Add(ex);
    }

    public double CalculateTotalVolume()
    {
        double total = 0;
        foreach (Exercise ex in Exercises)
        {
            total += ex.CalculateVolume();
        }
        return total;
    }   

    public void ViewAllExercise()
    {
        if (Exercises.Count == 0)
        {
            System.Console.WriteLine("No exercises added yet.");
            return;
        }

        foreach (Exercise ex in Exercises)
        {
            Console.WriteLine(ex);
        }
    }
    
}