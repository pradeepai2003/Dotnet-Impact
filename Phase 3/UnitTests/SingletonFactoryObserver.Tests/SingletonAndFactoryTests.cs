using System.Collections.Concurrent;
using SingletonFactoryObserver.Factory;
using SingletonFactoryObserver.Singleton;

namespace SingletonFactoryObserver.Tests
{
    // Task 3.4 - Singleton
    public class SingletonTests
    {
        [Fact]
        public void Instance_ReturnsSameObjectEveryTime()
        {
            Assert.Same(Logger.Instance, Logger.Instance);
            Assert.Equal(1, Logger.InstancesCreated);
        }

        [Fact]
        public void Instance_FromManyThreads_IsStillOneObject()
        {
            var seen = new ConcurrentBag<Logger>();
            Parallel.For(0, 50, _ => seen.Add(Logger.Instance));

            Assert.Single(seen.Distinct());
            Assert.Equal(1, Logger.InstancesCreated);
        }

        [Fact]
        public void Logger_HasNoPublicConstructor()
        {
            Assert.Empty(typeof(Logger).GetConstructors());
            Assert.True(typeof(Logger).IsSealed);
        }

        [Fact]
        public void Log_And_Clear_WorkOnTheSharedInstance()
        {
            Logger.Instance.Clear();
            Logger.Instance.Log("one");
            Logger.Instance.Log("two");

            Assert.Equal(new[] { "one", "two" }, Logger.Instance.Messages);
            Logger.Instance.Clear();
            Assert.Empty(Logger.Instance.Messages);
        }

        [Fact]
        public void LockLogger_ReturnsSameInstance_AcrossThreads()
        {
            var seen = new ConcurrentBag<LockLogger>();
            Parallel.For(0, 50, _ => seen.Add(LockLogger.Instance));
            Assert.Single(seen.Distinct());
        }

        [Fact]
        public void SingletonDemo_FiveThreadsAndFiveTasks_AllSeeOneHashCode()
        {
            IReadOnlyCollection<int> hashes = null!;
            string output = ConsoleCapture.Run(() => hashes = SingletonDemo.Run());

            Assert.Equal(10, hashes.Count);
            Assert.Single(hashes.Distinct());
            Assert.Equal(Logger.Instance.GetHashCode(), hashes.First());
            Assert.Contains("Distinct hash codes: 1, instances created: 1", output);
            Assert.Contains("LockLogger same instance: True", output);
        }
    }

    // Task 3.5 - Factory / Factory Method
    public class FactoryTests
    {
        [Theory]
        [InlineData("car", typeof(Car), 4)]
        [InlineData("bike", typeof(Bike), 2)]
        [InlineData("truck", typeof(Truck), 6)]
        [InlineData("  CAR ", typeof(Car), 4)]
        public void CreateVehicle_ReturnsCorrectType(string input, Type expected, int wheels)
        {
            IVehicle vehicle = VehicleFactory.CreateVehicle(input);

            Assert.IsType(expected, vehicle);
            Assert.Equal(wheels, vehicle.Wheels);
            Assert.Contains($"{wheels} wheels", vehicle.Drive());
            Assert.Equal(expected.Name, vehicle.Name);
        }

        [Fact]
        public void CreateVehicle_UnknownType_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => VehicleFactory.CreateVehicle("rocket"));
            Assert.Contains("Unknown vehicle type 'rocket'", ex.Message);
        }

        [Fact]
        public void CreateVehicle_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => VehicleFactory.CreateVehicle(null!));
        }

        [Fact]
        public void ConcreteVehicles_HaveNoPublicConstructor_SoCallersMustUseFactories()
        {
            foreach (Type t in new[] { typeof(Car), typeof(Bike), typeof(Truck) })
                Assert.Empty(t.GetConstructors());
        }

        [Theory]
        [InlineData(typeof(CarFactory), typeof(Car))]
        [InlineData(typeof(BikeFactory), typeof(Bike))]
        [InlineData(typeof(TruckFactory), typeof(Truck))]
        public void FactoryMethod_EachCreatorBuildsItsVehicle(Type creatorType, Type vehicleType)
        {
            var creator = (VehicleCreator)Activator.CreateInstance(creatorType)!;

            Assert.IsType(vehicleType, creator.CreateVehicle());
            Assert.StartsWith($"Delivered a {vehicleType.Name}:", creator.Deliver());
        }

        [Fact]
        public void FactoryDemo_Run_ShowsBothFactoryStyles()
        {
            string output = ConsoleCapture.Run(FactoryDemo.Run);

            Assert.Contains("Simple factory  : Truck is hauling cargo on 6 wheels", output);
            Assert.Contains("Unknown vehicle type 'rocket'", output);
            Assert.Contains("Factory method  : Delivered a Bike", output);
        }
    }
}
