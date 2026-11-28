using System;
using CityGeneration.Core;
using NUnit.Framework;

namespace CityGeneration.Tests
{
    public sealed class CityDataTests
    {
        [Test]
        public void Constructor_InitializesEveryCellAsEmpty()
        {
            var data = new CityData(12345, 4, 3);

            Assert.AreEqual(12345, data.Seed);
            Assert.AreEqual(4, data.Width);
            Assert.AreEqual(3, data.Height);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                Assert.NotNull(data.Cells[x, y]);
                Assert.AreEqual(CellType.Empty, data.Cells[x, y].Type);
            }
        }

        [Test]
        public void Constructor_RejectsInvalidDimensions()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CityData(0, 0, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CityData(0, 4, 0));
        }

        [Test]
        public void ContentEquals_ComparesCellData()
        {
            var left = new CityData(42, 2, 2);
            var right = new CityData(42, 2, 2);
            Assert.IsTrue(left.ContentEquals(right));

            right.SetCellType(1, 1, CellType.Road);
            Assert.IsFalse(left.ContentEquals(right));
        }
    }
}
