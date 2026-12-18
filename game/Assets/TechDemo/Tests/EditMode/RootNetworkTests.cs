using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class RootNetworkTests
    {
        private const int Seed = 1207;
        private RootNetwork _network;

        [OneTimeSetUp]
        public void Grow()
        {
            _network = new RootNetwork(RootTestSites.Field(Seed));
        }

        [Test]
        public void Network_SameSeed_GrowsTheSameRoots()
        {
            var again = new RootNetwork(RootTestSites.Field(Seed));
            Assert.AreEqual(_network.Nodes.Count, again.Nodes.Count);
            Assert.AreEqual(_network.Strands.Count, again.Strands.Count);
            Assert.AreEqual(_network.Fingerprint(), again.Fingerprint());
        }

        [Test]
        public void Network_OtherSeed_GrowsOtherRoots()
        {
            var other = new RootNetwork(RootTestSites.Field(Seed + 1));
            Assert.AreNotEqual(_network.Fingerprint(), other.Fingerprint());
        }

        [Test]
        public void Network_GroundRoots_StayOutOfTheLanes()
        {
            var nodes = _network.Nodes;
            for (var s = 0; s < _network.Strands.Count; s++)
            {
                var strand = _network.Strands[s];
                if (strand.Kind == RootStrand.Wall)
                {
                    continue;
                }
                for (var i = strand.First; i < strand.First + strand.Count; i++)
                {
                    var node = nodes[i];
                    if (node.Position.y + node.Radius <= 0f)
                    {
                        continue;
                    }
                    var clearance = _network.LaneClearance(new Vector2(node.Position.x, node.Position.z));
                    Assert.Greater(clearance, 0f, "a root shows inside a lane at " + node.Position);
                }
            }
        }

        [Test]
        public void Network_Roots_StayOutOfTheCamp()
        {
            var camp = new Vector2(WorldLayout.Camp.x, WorldLayout.Camp.z);
            for (var i = 0; i < _network.Nodes.Count; i++)
            {
                var node = _network.Nodes[i];
                if (node.Position.y + node.Radius <= 0f)
                {
                    continue;
                }
                var distance = (new Vector2(node.Position.x, node.Position.z) - camp).magnitude;
                Assert.Greater(distance, WorldLayout.CampRadius + 0.5f, "a root reaches into the camp at " + node.Position);
            }
        }

        [Test]
        public void Network_EveryRegion_GrowsTrunksAndCover()
        {
            Assert.Greater(_network.Length(RootStrand.Trunk), 150f);
            Assert.Greater(_network.Length(RootStrand.Branch), 300f);
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                Assert.Greater(_network.RegionCover(region), 0.12f, "region " + region + " is too bare");
            }
        }

        [Test]
        public void Network_Thickets_StayUnderTheCapAndOneDashAcross()
        {
            Assert.Greater(_network.Thickets.Count, WorldLayout.RegionCount);
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                Assert.LessOrEqual(_network.ThicketShare(region), RootNetwork.MaxThicketShare);
            }
            for (var i = 0; i < _network.Thickets.Count; i++)
            {
                Assert.LessOrEqual(_network.Thickets[i].z * 2f, 8f);
            }
        }

        [Test]
        public void Network_Chokes_LeaveAFairGapAndSpacing()
        {
            Assert.Greater(_network.Chokes.Count, 0);
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var count = 0;
                for (var i = 0; i < _network.Chokes.Count; i++)
                {
                    if (_network.Chokes[i].Region == region)
                    {
                        count++;
                    }
                }
                Assert.LessOrEqual(count, RootNetwork.MaxChokes);
            }
            for (var i = 0; i < _network.Chokes.Count; i++)
            {
                var choke = _network.Chokes[i];
                Assert.That(choke.Gap, Is.InRange(2.5f, 3f));
                for (var j = i + 1; j < _network.Chokes.Count; j++)
                {
                    Assert.GreaterOrEqual((choke.Center - _network.Chokes[j].Center).magnitude, RootNetwork.ChokeSpacing);
                }
            }
        }

        [Test]
        public void Footing_MouthRing_StaysOpenForTheFight()
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                var reach = WorldLayout.MouthRadius(region) + RootNetwork.MouthRing - 0.5f;
                for (var a = 0; a < 16; a++)
                {
                    var angle = a * Mathf.PI / 8f;
                    var p = new Vector2(mouth.x, mouth.z) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
                    Assert.AreEqual(FootingMath.Open, _network.Footing.StateAt(p.x, p.y), "slow ground at the mouth fight of region " + region);
                }
            }
        }

        [Test]
        public void Network_Snags_StandOffTheMouthFight()
        {
            for (var i = 0; i < _network.Snags.Count; i++)
            {
                var snag = _network.Snags[i];
                var p = new Vector2(snag.x, snag.y);
                var region = WorldLayout.RegionAt(new Vector3(p.x, 0f, p.y));
                var mouth = WorldLayout.MouthPosition(region);
                var gap = (p - new Vector2(mouth.x, mouth.z)).magnitude - WorldLayout.MouthRadius(region);
                Assert.GreaterOrEqual(gap, RootNetwork.SnagMouthGap - 0.01f);
            }
        }

        [Test]
        public void Network_Chokes_StayOffTheRouteToTheMouth()
        {
            for (var i = 0; i < _network.Chokes.Count; i++)
            {
                var choke = _network.Chokes[i];
                Assert.GreaterOrEqual(RootNetwork.RouteGap(choke.Center, choke.Region), RootNetwork.RouteClear);
            }
        }

        [Test]
        public void Network_Chokes_StayClearOfTheMouthFight()
        {
            for (var i = 0; i < _network.Chokes.Count; i++)
            {
                var choke = _network.Chokes[i];
                var mouth = WorldLayout.MouthPosition(choke.Region);
                var gap = (choke.Center - new Vector2(mouth.x, mouth.z)).magnitude;
                Assert.GreaterOrEqual(gap, WorldLayout.MouthRadius(choke.Region) + RootNetwork.ChokeMouthGap);
            }
        }

        [Test]
        public void Network_Pools_StayApartAndOffTheLanes()
        {
            Assert.Greater(_network.Pools.Count, 0);
            for (var i = 0; i < _network.Pools.Count; i++)
            {
                var pool = _network.Pools[i];
                Assert.Greater(_network.LaneClearance(new Vector2(pool.x, pool.y)), pool.z);
                for (var j = i + 1; j < _network.Pools.Count; j++)
                {
                    var other = _network.Pools[j];
                    Assert.GreaterOrEqual((new Vector2(pool.x, pool.y) - new Vector2(other.x, other.y)).magnitude, RootNetwork.PoolSpacing);
                }
            }
        }

        [Test]
        public void Network_MainLanes_ReachEveryMouth()
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var stops = RootLanes.MainStops(region);
                RootLane main = null;
                for (var i = 0; i < _network.Lanes.Count; i++)
                {
                    if (_network.Lanes[i].Region == region && _network.Lanes[i].Main)
                    {
                        main = _network.Lanes[i];
                    }
                }
                Assert.IsNotNull(main, "region " + region + " has no main lane");
                for (var s = 0; s < stops.Length; s++)
                {
                    Assert.Less(main.Distance(stops[s]), 1f, "the main lane of region " + region + " misses stop " + s);
                }
            }
        }

        [Test]
        public void Footing_Lanes_StayOpenAndPatchesSlow()
        {
            var footing = _network.Footing;
            for (var l = 0; l < _network.Lanes.Count; l++)
            {
                var lane = _network.Lanes[l];
                for (var d = 0f; d <= lane.Length; d += 1f)
                {
                    var point = lane.At(d, out _);
                    Assert.AreEqual(FootingMath.Open, footing.StateAt(point.x, point.y), "a lane cell is not open at " + point);
                }
            }
            for (var i = 0; i < _network.Thickets.Count; i++)
            {
                Assert.AreEqual(FootingMath.Thicket, footing.StateAt(_network.Thickets[i].x, _network.Thickets[i].y));
            }
            for (var i = 0; i < _network.Pools.Count; i++)
            {
                Assert.AreEqual(FootingMath.Tar, footing.StateAt(_network.Pools[i].x, _network.Pools[i].y));
            }
            Assert.AreEqual(FootingMath.Open, footing.StateAt(WorldLayout.Camp.x, WorldLayout.Camp.z));
        }

        [Test]
        public void Network_Debris_LiesOffTheLanes()
        {
            Assert.Greater(_network.Debris.Count, 0);
            for (var i = 0; i < _network.Debris.Count; i++)
            {
                var item = _network.Debris[i];
                Assert.Greater(_network.LaneClearance(new Vector2(item.x, item.y)), 0.6f);
            }
        }

        [Test]
        public void Network_Snags_StandDeepInTheTangle()
        {
            Assert.Greater(_network.Snags.Count, WorldLayout.RegionCount);
            for (var i = 0; i < _network.Snags.Count; i++)
            {
                var snag = _network.Snags[i];
                Assert.Greater(_network.LaneClearance(new Vector2(snag.x, snag.y)), 3f, "a snag stands too close to a lane");
                Assert.That(snag.w, Is.InRange(2.4f, 4.2f));
            }
        }

        [Test]
        public void Mesher_Chunks_HoldEveryStrandUnderBudget()
        {
            var writers = RootMesher.Write(_network, Seed);
            Assert.AreEqual(RootMesher.ChunkCount, writers.Length);
            var triangles = 0;
            for (var i = 0; i < writers.Length; i++)
            {
                triangles += writers[i].TriangleCount;
            }
            Assert.Greater(triangles, 20000);
            Assert.Less(triangles, 1200000);
        }

        [Test]
        public void Paint_WallAndClimbRoots_KeepTheirRigidFlags()
        {
            var node = new RootNode(Vector3.zero, 0.2f, Vector3.up, 1f, 0.5f, 0.25f);
            Assert.AreEqual(RootMeshWriter.WallRigid, RootMeshWriter.Paint(RootStrand.Wall, node, 0.5f).a);
            Assert.AreEqual(RootMeshWriter.ClimbRigid, RootMeshWriter.Paint(RootStrand.Climb, node, 0.5f).a);
            Assert.Less(RootMeshWriter.Paint(RootStrand.Branch, node, 0f).a, 230);
            Assert.Greater(RootMeshWriter.Paint(RootStrand.Branch, node, 0f).a, RootMeshWriter.Paint(RootStrand.Branch, node, 1f).a);
            Assert.AreEqual(128, RootMeshWriter.Paint(RootStrand.Trunk, node, 0f).b, 1);
        }
    }
}
