// Task 3.5 - Simple Factory, then Factory Method.
namespace SingletonFactoryObserver.Factory
{
    public interface IVehicle
    {
        string Name { get; }
        int Wheels { get; }
        string Drive();
    }

    // 'internal' constructors: code outside this assembly cannot 'new' these up;
    // it has to go through a factory.
    public class Car : IVehicle
    {
        internal Car() { }
        public string Name => "Car";
        public int Wheels => 4;
        public string Drive() => "Car is driving on 4 wheels";
    }

    public class Bike : IVehicle
    {
        internal Bike() { }
        public string Name => "Bike";
        public int Wheels => 2;
        public string Drive() => "Bike is riding on 2 wheels";
    }

    public class Truck : IVehicle
    {
        internal Truck() { }
        public string Name => "Truck";
        public int Wheels => 6;
        public string Drive() => "Truck is hauling cargo on 6 wheels";
    }

    // SIMPLE FACTORY: one static method decides which concrete class to build.
    // Downside: adding a vehicle means editing this switch (violates Open/Closed).
    public static class VehicleFactory
    {
        public static IVehicle CreateVehicle(string type) =>
            (type ?? throw new ArgumentNullException(nameof(type))).Trim().ToLowerInvariant() switch
            {
                "car" => new Car(),
                "bike" => new Bike(),
                "truck" => new Truck(),
                _ => throw new ArgumentException($"Unknown vehicle type '{type}'.", nameof(type))
            };
    }

    /*
     * FACTORY METHOD: the creation step is an abstract method; each subclass decides what
     * to create. New vehicle = new factory subclass, no existing code edited (Open/Closed).
     * The base class can also run shared logic around the creation (here: Deliver()).
     */
    public abstract class VehicleCreator
    {
        public abstract IVehicle CreateVehicle();   // <- the factory method

        public string Deliver()
        {
            IVehicle vehicle = CreateVehicle();
            return $"Delivered a {vehicle.Name}: {vehicle.Drive()}";
        }
    }

    public class CarFactory : VehicleCreator
    {
        public override IVehicle CreateVehicle() => new Car();
    }

    public class BikeFactory : VehicleCreator
    {
        public override IVehicle CreateVehicle() => new Bike();
    }

    public class TruckFactory : VehicleCreator
    {
        public override IVehicle CreateVehicle() => new Truck();
    }

    public static class FactoryDemo
    {
        public static void Run()
        {
            // The caller never writes 'new Car()' etc.
            foreach (string type in new[] { "car", "bike", "truck" })
            {
                IVehicle v = VehicleFactory.CreateVehicle(type);
                Console.WriteLine($"  Simple factory  : {v.Drive()}");
            }

            try
            {
                VehicleFactory.CreateVehicle("rocket");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"  Simple factory  : {ex.Message}");
            }

            VehicleCreator[] creators = { new CarFactory(), new BikeFactory(), new TruckFactory() };
            foreach (VehicleCreator creator in creators)
                Console.WriteLine($"  Factory method  : {creator.Deliver()}");
        }
    }
}
