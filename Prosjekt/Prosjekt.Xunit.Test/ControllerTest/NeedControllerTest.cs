using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using NetTopologySuite.Features;
using Prosjekt.Controllers;
using Prosjekt.Models.Authorization;
using Prosjekt.Models.Entities;
using Prosjekt.Models.Enums;
using Prosjekt.Models.ViewModels;
using Prosjekt.Xunit.Test.Fakes;
using System.Security.Claims;
using NtsPoint = NetTopologySuite.Geometries.Point;
using NtsPolygon = NetTopologySuite.Geometries.Polygon;

namespace Prosjekt.Xunit.Test.ControllerTest
{
    public class NeedControllerTest
    {
        private static FeatureCollection GetFeatures(IActionResult result)
        {
            var jsonResult = Assert.IsType<JsonResult>(result);
            return Assert.IsType<FeatureCollection>(jsonResult.Value);
        }

        private static NeedController CreateSignedInController(FakeNeedRepository repo, bool isAdmin)
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, "user-1") };
            if (isAdmin)
            {
                claims.Add(new Claim(ClaimTypes.Role, RoleNames.Admin));
            }

            return new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository())
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
                    }
                }
            };
        }

        [Fact]
        public void Index_ReturnsViewWithEmptyNeedList()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var result = controller.Index();

            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<NeedCreatorViewModel>(viewResult.Model);
            Assert.Empty(model.NeedList);
        }

        [Fact]
        public async Task Create_MissingCoordinates_ReturnsIndexViewWithError()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                {
                    new NeedViewModel { Name = "Vann" }
                }
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Index", viewResult.ViewName);
            Assert.False(controller.ModelState.IsValid);
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Create_InvalidCoordinates_ReturnsIndexViewWithError()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                {
                    new NeedViewModel { Name = "Vann" }
                },
                Latitude = 200,
                Longitude = 10
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Index", viewResult.ViewName);
            Assert.False(controller.ModelState.IsValid);
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Create_AllNamesEmpty_ReturnsIndexViewWithError()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                {
                    new NeedViewModel { Name = "" }
                },
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Index", viewResult.ViewName);
            Assert.False(controller.ModelState.IsValid);
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Create_ValidModel_AddsNeedAndRedirectsToOverview()
        {
            var repo = new FakeNeedRepository();
            var controller = CreateSignedInController(repo, isAdmin: true);

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                {
                    new NeedViewModel { Name = "Vann" }
                },
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Create",viewResult.ViewName);

            var savedNeed = Assert.Single(repo.Needs);
            Assert.Equal("Vann", savedNeed.Name);
            Assert.Equal("user-1", savedNeed.UserId);
        }

        [Theory]
        [InlineData("{tull")]
        [InlineData("[]")]
        [InlineData("\"bare tekst\"")]
        [InlineData("{\"a\":1}")]
        [InlineData("{\"type\":\"Polygon\",\"coordinates\":[]}")]
        [InlineData("{\"type\":\"Feature\",\"properties\":{},\"geometry\":null}")]
        public async Task Create_InvalidArea_ReturnsIndexWithErrorAndSavesNothing(string area)
        {
            var repo = new FakeNeedRepository();
            var controller = CreateSignedInController(repo, isAdmin: true);
            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel> { new NeedViewModel { Name = "Vann" } },
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned,
                AreaGeoJson = area
            };

            var result = await controller.Create(model);

            Assert.Equal("Index", Assert.IsType<ViewResult>(result).ViewName);
            Assert.True(controller.ModelState.ContainsKey(nameof(NeedCreatorViewModel.AreaGeoJson)));
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Create_ValidArea_SavesArea()
        {
            const string area = "{\"type\":\"Feature\",\"properties\":{},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[7.99,58.14],[8.00,58.14],[8.00,58.15],[7.99,58.14]]]}}";
            var repo = new FakeNeedRepository();
            var controller = CreateSignedInController(repo, isAdmin: true);
            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel> { new NeedViewModel { Name = "Vann" } },
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned,
                AreaGeoJson = area
            };

            await controller.Create(model);

            Assert.Equal(area, Assert.Single(repo.Needs).AreaGeoJson);
        }

        [Theory]
        [InlineData("{tull")]
        [InlineData("{\"type\":\"Polygon\",\"coordinates\":[]}")]
        public async Task Edit_Post_InvalidArea_ReturnsViewWithErrorAndKeepsOldArea(string area)
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", AreaGeoJson = null, Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Mat",
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned,
                AreaGeoJson = area
            };

            var result = await controller.Edit(1, model);

            Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ContainsKey(nameof(NeedViewModel.AreaGeoJson)));
            Assert.Null(repo.Needs.Single().AreaGeoJson);
            Assert.Equal("Vann", repo.Needs.Single().Name);
        }

        [Fact]
        public async Task Create_MissingDeadlineOnRow_StillSavesNeed()
        {
            var repo = new FakeNeedRepository();
            var controller = CreateSignedInController(repo, isAdmin: true);
            controller.ModelState.AddModelError("NeedList[0].Deadline", "Required");

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                {
                    new NeedViewModel { Name = "Vann" }
                },
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Create", viewResult.ViewName);
            Assert.Single(repo.Needs);
        }

        [Fact]
        public async Task Create_MissingDeadline_ReturnsViewWithErrorAndSavesNothing()
        {
            var repo = new FakeNeedRepository();
            var controller = CreateSignedInController(repo, isAdmin: true);

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                {
                    new NeedViewModel { Name = "Vann" }
                },
                Latitude = 58.1467,
                Longitude = 7.9956
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Index", viewResult.ViewName);
            Assert.True(controller.ModelState.ContainsKey(nameof(NeedCreatorViewModel.Deadline)));
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Create_UndefinedImportance_ReturnsViewWithErrorAndSavesNothing()
        {
            var repo = new FakeNeedRepository();
            var controller = CreateSignedInController(repo, isAdmin: true);

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                {
                    new NeedViewModel { Name = "Vann" }
                },
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0),
                Importance = ImportanceLevel.Undefined
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Index", viewResult.ViewName);
            Assert.True(controller.ModelState.ContainsKey(nameof(NeedCreatorViewModel.Importance)));
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Edit_Post_UndefinedImportance_ReturnsViewWithErrorAndKeepsPriority()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", Priority = "Acute", Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Vann",
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0)
            };

            var result = await controller.Edit(1, model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Same(model, viewResult.Model);
            Assert.True(controller.ModelState.ContainsKey(nameof(NeedViewModel.Importance)));
            Assert.Equal("Acute", repo.Needs.Single().Priority);
        }

        [Fact]
        public async Task Create_TwoNeeds_AddsBothToRepository()
        {
            var repo = new FakeNeedRepository();
            var controller = CreateSignedInController(repo, isAdmin: true);

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                {
                    new NeedViewModel { Name = "Vann" },
                    new NeedViewModel { Name = "Traktor" }
                },
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Create", viewResult.ViewName);

            Assert.Equal(2, repo.Needs.Count);
            Assert.Contains(repo.Needs, n => n.Name == "Vann");
            Assert.Contains(repo.Needs, n => n.Name == "Traktor");
        }

        [Fact]
        public async Task Overview_ReturnsViewWithAllNeeds()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            repo.Needs.Add(new Need { Id = 2, Name = "Traktor", Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var result = await controller.Overview();

            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<List<NeedViewModel>>(viewResult.Model);
            Assert.Equal(2, model.Count);
            Assert.Contains(model, n => n.Name == "Vann");
            Assert.Contains(model, n => n.Name == "Traktor");
        }

        /// <summary>
        /// Oversikten viser hvem som meldte behovet. Ukjente brukere gir tomt navn.
        /// </summary>
        [Fact]
        public async Task Overview_ShowsWhoReportedTheNeed()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", UserId = "koordinator-1", Coords = new Coordinates(58.1467, 7.9956) });
            repo.Needs.Add(new Need { Id = 2, Name = "Traktor", UserId = "slettet-bruker", Coords = new Coordinates(58.1467, 7.9956) });
            var users = new FakeUserRepository();
            users.Names["koordinator-1"] = "Kari Nordmann";
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), users);

            var result = await controller.Overview();

            var model = Assert.IsType<List<NeedViewModel>>(Assert.IsType<ViewResult>(result).Model);
            Assert.Equal("Kari Nordmann", model.Single(n => n.Id == 1).ReportedBy);
            Assert.Null(model.Single(n => n.Id == 2).ReportedBy);
        }

        [Fact]
        public async Task Match_ShowsOwnerName()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Category = "Other", Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource
            {
                Id = 5, Name = "Aggregat", Category = "Tool", IsAvailable = true, AvailableTo = DateTime.UtcNow.AddDays(7), Quantity = 1,
                UserId = "user-2", Coords = new Coordinates(58.15, 8.0)
            });
            var users = new FakeUserRepository();
            users.Names["user-2"] = "Ola Nordmann";
            var controller = new NeedController(needs, resources, new FakeAllocationRepository(), new FakeNotificationRepository(), users);

            var result = await controller.Match(1);

            var matches = Assert.IsType<List<ResourceMatchViewModel>>(Assert.IsType<ViewResult>(result).Model);
            Assert.Equal("Ola Nordmann", Assert.Single(matches).OwnerName);
        }

        [Fact]
        public async Task Edit_Get_UnknownId_ReturnsNotFound()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var result = await controller.Edit(99);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Edit_Get_ExistingId_ReturnsViewWithNeed()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var result = await controller.Edit(1);

            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<NeedViewModel>(viewResult.Model);
            Assert.Equal(1, model.Id);
            Assert.Equal("Vann", model.Name);
            Assert.Equal(58.1467, model.Latitude);
        }

        [Fact]
        public async Task Edit_Post_IdMismatch_ReturnsBadRequest()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel { Id = 2, Name = "Vann", Latitude = 58.1467, Longitude = 7.9956 };

            var result = await controller.Edit(1, model);

            Assert.IsType<BadRequestResult>(result);
        }

        [Fact]
        public async Task Edit_Post_MissingCoordinates_ReturnsViewWithError()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel { Id = 1, Name = "Vann" };

            var result = await controller.Edit(1, model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Same(model, viewResult.Model);
            Assert.False(controller.ModelState.IsValid);
        }

        [Fact]
        public async Task Edit_Post_UnknownId_ReturnsNotFound()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel { Id = 99, Name = "Vann", Latitude = 58.1467, Longitude = 7.9956, Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned };

            var result = await controller.Edit(99, model);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Edit_Post_ValidModel_UpdatesNeedAndRedirects()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Mat",
                Status = EntryStatus.UnderReview,
                Latitude = 59.9,
                Longitude = 10.7,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Edit(1, model);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Overview", redirect.ActionName);

            var updatedNeed = Assert.Single(repo.Needs);
            Assert.Equal("Mat", updatedNeed.Name);
            Assert.Equal(EntryStatus.UnderReview, updatedNeed.Status);
            Assert.Equal(59.9, updatedNeed.Coords.Latitude);
        }

        [Fact]
        public async Task Delete_RemovesNeedAndRedirectsToOverview()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var result = await controller.Delete(1);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Overview", redirect.ActionName);
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Edit_Post_SkipsStatusStep_ReturnsViewWithErrorAndKeepsStatus()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.New,
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.Resolved,
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Edit(1, model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Same(model, viewResult.Model);
            Assert.False(controller.ModelState.IsValid);
            Assert.True(controller.ModelState.ContainsKey(nameof(NeedViewModel.Status)));

            var need = Assert.Single(repo.Needs);
            Assert.Equal(EntryStatus.New, need.Status);
        }

        [Fact]
        public async Task Edit_Post_AssignedToResolved_ReturnsResourcesAndNotifiesOwner()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.Assigned, Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 1, IsAvailable = false, UserId = "eier-1", Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            var notifications = new FakeNotificationRepository();
            var controller = new NeedController(needs, resources, allocations, notifications, new FakeUserRepository());
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.Resolved,
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Edit(1, model);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(EntryStatus.Resolved, needs.Needs.Single().Status);
            Assert.Empty(await allocations.GetAllAsync());
            Assert.True(resources.Resources.Single().IsAvailable);
            Assert.Contains(notifications.Notifications, n => n.UserId == "eier-1");
        }

        [Fact]
        public async Task Edit_Post_AssignedToUnderReviewWithAllocations_ReturnsViewWithErrorAndKeepsAllocations()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.Assigned, Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 1, IsAvailable = false, Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            var controller = new NeedController(needs, resources, allocations, new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.UnderReview,
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Edit(1, model);

            Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ContainsKey(nameof(NeedViewModel.Status)));
            Assert.Equal(EntryStatus.Assigned, needs.Needs.Single().Status);
            Assert.Single(await allocations.GetAllAsync());
        }

        [Theory]
        [InlineData(EntryStatus.UnderReview)]
        [InlineData(EntryStatus.Resolved)]
        public async Task Edit_Post_ToAssignedWithoutAllocations_ReturnsViewWithErrorAndKeepsStatus(EntryStatus fra)
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = fra, Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(needs, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.Assigned,
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Edit(1, model);

            Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ContainsKey(nameof(NeedViewModel.Status)));
            Assert.Equal(fra, needs.Needs.Single().Status);
        }

        [Fact]
        public async Task Edit_Post_OneStatusStepBack_UpdatesStatusAndRedirects()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.Assigned,
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.UnderReview,
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Edit(1, model);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Overview", redirect.ActionName);

            var need = Assert.Single(repo.Needs);
            Assert.Equal(EntryStatus.UnderReview, need.Status);
        }

        [Fact]
        public async Task Create_NullNeedList_ReturnsIndexViewWithError()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var model = new NeedCreatorViewModel
            {
                NeedList = null!,
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Index", viewResult.ViewName);
            Assert.Single(model.NeedList);
            Assert.False(controller.ModelState.IsValid);
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Create_InvalidModelState_ReturnsIndexView()
        {
            var repo = new FakeNeedRepository();
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            controller.ModelState.AddModelError("NeedList[0].Phone", "Required");

            var model = new NeedCreatorViewModel
            {
                NeedList = new List<NeedViewModel>
                  {
                      new NeedViewModel { Name = "Vann" }
                  },
                Latitude = 58.1467,
                Longitude = 7.9956,
                Deadline = new DateTime(2026, 12, 1, 12, 0, 0), Importance = ImportanceLevel.Planned
            };

            var result = await controller.Create(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Index", viewResult.ViewName);
            Assert.Empty(repo.Needs);
        }

        [Fact]
        public async Task Edit_Post_InvalidCoordinates_ReturnsViewWithError()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Coords = new Coordinates(58.1467,
7.9956)
            });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            var model = new NeedViewModel { Id = 1, Name = "Mat", Latitude = 200, Longitude = 10 };

            var result = await controller.Edit(1, model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Same(model, viewResult.Model);
            Assert.False(controller.ModelState.IsValid);
            Assert.Equal("Vann", repo.Needs.Single().Name);
        }

        [Fact]
        public async Task Edit_Post_InvalidModelState_ReturnsView()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Coords = new Coordinates(58.1467,
7.9956)
            });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());
            controller.ModelState.AddModelError("Phone", "Required");
            var model = new NeedViewModel
            {
                Id = 1,
                Name = "Mat",
                Latitude = 58.1467,
                Longitude =
7.9956
            };

            var result = await controller.Edit(1, model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Same(model, viewResult.Model);
            Assert.Equal("Vann", repo.Needs.Single().Name);
        }

        [Fact]
        public async Task GetInformation_Admin_ReturnsJsonWithAllNeeds()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Category = "Food",
                Priority = "Acute",
                Status = EntryStatus.Assigned,
                Coords = new Coordinates(58.1467, 7.9956)
            });
            repo.Needs.Add(new Need
            {
                Id = 2,
                Name = "Traktor",
                Coords = new Coordinates(59.9, 10.7)
            });
            var controller = CreateSignedInController(repo, isAdmin: true);

            var result = await controller.GetInformation();

            var features = GetFeatures(result);
            Assert.Equal(2, features.Count);

            var vann = features.Single(f => (string)f.Attributes["name"] == "Vann");
            Assert.Equal(NeedType.Food, (NeedType)vann.Attributes["type"]);
            Assert.Equal(ImportanceLevel.Acute, (ImportanceLevel)vann.Attributes["importance"]);
            Assert.Equal(EntryStatus.Assigned, (EntryStatus)vann.Attributes["status"]);

            /// <summary>
            /// X er lengdegrad, Y er breddegrad
            /// </summary>
            var punkt = Assert.IsType<NtsPoint>(vann.Geometry);
            Assert.Equal(58.1467, punkt.Y);
            Assert.Equal(7.9956, punkt.X);
        }

        [Fact]
        public async Task GetInformation_IncludesDeadlineInNorwegianTimeAndAllocatedResources()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                NeededBy = new DateTime(2026, 11, 18, 15, 0, 0, DateTimeKind.Utc),
                Coords = new Coordinates(58.1467, 7.9956)
            });
            repo.Needs.Add(new Need
            {
                Id = 2,
                Name = "Traktor",
                Coords = new Coordinates(59.9, 10.7)
            });

            /// <summary>
            /// To tildelinger av samme ressurs teller som én ressurs
            /// </summary>
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 10 });
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 10 });
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 11 });

            var controller = new NeedController(repo, new FakeResourceRepository(), allocations, new FakeNotificationRepository(), new FakeUserRepository())
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                        {
                            new Claim(ClaimTypes.NameIdentifier, "user-1"),
                            new Claim(ClaimTypes.Role, RoleNames.Admin)
                        }, "Test"))
                    }
                }
            };

            var result = await controller.GetInformation();

            var features = GetFeatures(result);
            var vann = features.Single(f => (string)f.Attributes["name"] == "Vann");
            var traktor = features.Single(f => (string)f.Attributes["name"] == "Traktor");

            /// <summary>
            /// 15:00 UTC er 16:00 norsk vintertid
            /// </summary>
            Assert.Equal("2026-11-18T16:00", vann.Attributes["deadline"]);
            Assert.Equal(2, vann.Attributes["allocatedResources"]);

            Assert.Equal(string.Empty, traktor.Attributes["deadline"]);
            Assert.Equal(0, traktor.Attributes["allocatedResources"]);
        }

        [Fact]
        public async Task GetInformation_UnknownCategoryAndPriority_UsesOtherAndPlanned()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Category = "FinnesIkke",
                Priority = "FinnesIkke",
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var controller = CreateSignedInController(repo, isAdmin: true);

            var result = await controller.GetInformation();

            var need = Assert.Single(GetFeatures(result));
            Assert.Equal(NeedType.Other, (NeedType)need.Attributes["type"]);
            Assert.Equal(ImportanceLevel.Planned, (ImportanceLevel)need.Attributes["importance"]);
        }

        [Fact]
        public async Task GetInformation_NotSignedIn_ReturnsChallenge()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(repo, new FakeResourceRepository(), new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository())
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };

            var result = await controller.GetInformation();

            Assert.IsType<ChallengeResult>(result);
        }

        [Fact]
        public async Task GetInformation_RegularUser_HidesPhoneButKeepsArea()
        {
            /// <summary>
            /// Leaflet lagrer området som en hel Feature
            /// </summary>
            const string area = "{\"type\":\"Feature\",\"properties\":{},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[7.99,58.14],[8.00,58.14],[8.00,58.15],[7.99,58.14]]]}}";
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", PhoneNumber = "12345678", AreaGeoJson = area, Status = EntryStatus.Resolved, Coords = new Coordinates(58.1467, 7.9956) });
            var controller = CreateSignedInController(repo, isAdmin: false);

            var result = await controller.GetInformation();

            var need = Assert.Single(GetFeatures(result));
            Assert.IsType<NtsPolygon>(need.Geometry);
            Assert.Equal(58.1467, (double)need.Attributes["latitude"]);
            Assert.Equal(7.9956, (double)need.Attributes["longitude"]);
            Assert.Equal(string.Empty, need.Attributes["phone"]);
        }

        [Fact]
        public async Task GetInformation_AreaAsPlainGeometry_IsAlsoIncluded()
        {
            const string area = "{\"type\":\"Polygon\",\"coordinates\":[[[7.99,58.14],[8.00,58.14],[8.00,58.15],[7.99,58.14]]]}";
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", AreaGeoJson = area, Coords = new Coordinates(58.1467, 7.9956) });
            var controller = CreateSignedInController(repo, isAdmin: true);

            var result = await controller.GetInformation();

            var need = Assert.Single(GetFeatures(result));
            Assert.IsType<NtsPolygon>(need.Geometry);
        }

        [Fact]
        public async Task GetInformation_InvalidArea_ReturnsOnlyPoint()
        {
            var repo = new FakeNeedRepository();
            repo.Needs.Add(new Need { Id = 1, Name = "Vann", AreaGeoJson = "ikke gyldig json", Coords = new Coordinates(58.1467, 7.9956) });
            var controller = CreateSignedInController(repo, isAdmin: true);

            var result = await controller.GetInformation();

            var need = Assert.Single(GetFeatures(result));
            Assert.IsType<NtsPoint>(need.Geometry);
        }

        [Fact]
        public async Task Allocate_UnavailableResource_AddsNothingAndShowsError()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 2, IsAvailable = false, Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            var controller = new NeedController(needs, resources, allocations, new FakeNotificationRepository(), new FakeUserRepository())
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new EmptyTempDataProvider())
            };

            var result = await controller.Allocate(1, 1, 1);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Match", redirect.ActionName);
            Assert.Empty(await allocations.GetAllAsync());
            Assert.Equal(EntryStatus.New, needs.Needs.Single().Status);
            Assert.NotNull(controller.TempData["Error"]);
        }

        [Fact]
        public async Task Allocate_ResolvedNeed_AddsNothingAndShowsError()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.Resolved, Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 2, IsAvailable = true, AvailableTo = DateTime.UtcNow.AddDays(7), Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            var notifications = new FakeNotificationRepository();
            var controller = new NeedController(needs, resources, allocations, notifications, new FakeUserRepository())
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new EmptyTempDataProvider())
            };

            var result = await controller.Allocate(1, 1, 1);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Match", redirect.ActionName);
            Assert.Empty(await allocations.GetAllAsync());
            Assert.Equal(EntryStatus.Resolved, needs.Needs.Single().Status);
            Assert.True(resources.Resources.Single().IsAvailable);
            Assert.NotNull(controller.TempData["Error"]);
        }

        [Fact]
        public async Task Allocate_AvailableResource_AddsAllocationAndAssignsNeed()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 2, IsAvailable = true, AvailableTo = DateTime.UtcNow.AddDays(7), Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            var controller = new NeedController(needs, resources, allocations, new FakeNotificationRepository(), new FakeUserRepository());

            await controller.Allocate(1, 1, 1);

            Assert.Single(await allocations.GetAllAsync());
            Assert.Equal(EntryStatus.Assigned, needs.Needs.Single().Status);
        }

        [Fact]
        public async Task Allocate_ExpiredResource_AddsNothingAndShowsError()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 2, IsAvailable = true, AvailableTo = DateTime.UtcNow.AddDays(-1), Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            var controller = new NeedController(needs, resources, allocations, new FakeNotificationRepository(), new FakeUserRepository())
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new EmptyTempDataProvider())
            };

            var result = await controller.Allocate(1, 1, 1);

            Assert.Equal("Match", Assert.IsType<RedirectToActionResult>(result).ActionName);
            Assert.Empty(await allocations.GetAllAsync());
            Assert.Equal(EntryStatus.New, needs.Needs.Single().Status);
            Assert.NotNull(controller.TempData["Error"]);
        }

        [Fact]
        public async Task Match_DoesNotShowExpiredResources()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Category = "Other", Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Utløpt", Category = "Tool", IsAvailable = true, AvailableTo = DateTime.UtcNow.AddDays(-1), Coords = new Coordinates(58.15, 8.0) });
            resources.Resources.Add(new Resource { Id = 2, Name = "Ledig", Category = "Tool", IsAvailable = true, AvailableTo = DateTime.UtcNow.AddDays(1), Coords = new Coordinates(58.15, 8.0) });
            var controller = new NeedController(needs, resources, new FakeAllocationRepository(), new FakeNotificationRepository(), new FakeUserRepository());

            var result = await controller.Match(1);

            var matches = Assert.IsType<List<ResourceMatchViewModel>>(Assert.IsType<ViewResult>(result).Model);
            Assert.Equal("Ledig", Assert.Single(matches).Name);
        }

        [Fact]
        public async Task Deallocate_AllocationBelongsToOtherNeed_ReturnsNotFoundAndChangesNothing()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.Assigned, Coords = new Coordinates(58.1467, 7.9956) });
            needs.Needs.Add(new Need { Id = 2, Name = "Traktor", Status = EntryStatus.Assigned, Coords = new Coordinates(59.9, 10.7) });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            var allocationId = (await allocations.GetAllAsync()).Single().Id;
            var controller = new NeedController(needs, new FakeResourceRepository(), allocations, new FakeNotificationRepository(), new FakeUserRepository());

            var result = await controller.Deallocate(allocationId, needId: 2);

            Assert.IsType<NotFoundResult>(result);
            Assert.Single(await allocations.GetAllAsync());
            Assert.All(needs.Needs, n => Assert.Equal(EntryStatus.Assigned, n.Status));
        }

        [Fact]
        public async Task Deallocate_LastAllocation_RemovesItAndMovesNeedToUnderReview()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.Assigned, Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            var allocationId = (await allocations.GetAllAsync()).Single().Id;
            var controller = new NeedController(needs, new FakeResourceRepository(), allocations, new FakeNotificationRepository(), new FakeUserRepository());

            var result = await controller.Deallocate(allocationId, needId: 1);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Empty(await allocations.GetAllAsync());
            Assert.Equal(EntryStatus.UnderReview, needs.Needs.Single().Status);
        }

        [Fact]
        public async Task Resolve_AssignedNeed_ReturnsResources()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.Assigned, Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 2, IsAvailable = false, Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 2 });
            var controller = new NeedController(needs, resources, allocations, new FakeNotificationRepository(), new FakeUserRepository());

            var result = await controller.Resolve(1);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(EntryStatus.Resolved, needs.Needs.Single().Status);
            Assert.Empty(await allocations.GetByNeedAsync(1));
            Assert.True(resources.Resources.Single().IsAvailable);
        }

        [Fact]
        public async Task Resolve_OnlyReturnsAllocationsForThisNeed()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.Assigned, Coords = new Coordinates(58.1467, 7.9956) });
            needs.Needs.Add(new Need { Id = 2, Name = "Strøm", Status = EntryStatus.Assigned, Coords = new Coordinates(59.9, 10.7) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 2, IsAvailable = false, Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            await allocations.AddAsync(new Allocation { NeedId = 2, ResourceId = 1, Quantity = 1 });
            var controller = new NeedController(needs, resources, allocations, new FakeNotificationRepository(), new FakeUserRepository());

            await controller.Resolve(1);

            Assert.Empty(await allocations.GetByNeedAsync(1));
            Assert.Single(await allocations.GetByNeedAsync(2));
            /// <summary>
            /// Én av to er ledig igjen, så ressursen er tilgjengelig
            /// </summary>
            Assert.True(resources.Resources.Single().IsAvailable);
        }

        [Fact]
        public async Task Resolve_NewNeed_KeepsAllocations()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.New, Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 1, IsAvailable = false, Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            var controller = new NeedController(needs, resources, allocations, new FakeNotificationRepository(), new FakeUserRepository())
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new EmptyTempDataProvider())
            };

            var result = await controller.Resolve(1);

            Assert.Equal(EntryStatus.New, needs.Needs.Single().Status);
            Assert.Single(await allocations.GetByNeedAsync(1));
            Assert.False(resources.Resources.Single().IsAvailable);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Match", redirect.ActionName);
            Assert.NotNull(controller.TempData["Error"]);
        }

        [Theory]
        [InlineData(EntryStatus.New)]
        [InlineData(EntryStatus.Assigned)]
        [InlineData(EntryStatus.Resolved)]
        public async Task Match_SetsNeedStatusForButtons(EntryStatus status)
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = status, Coords = new Coordinates(58.1467, 7.9956) });
            var controller = new NeedController(needs, new FakeResourceRepository(), new FakeAllocationRepository(),
                new FakeNotificationRepository(), new FakeUserRepository());

            await controller.Match(1);

            Assert.Equal(status, (EntryStatus)controller.ViewBag.NeedStatus);
        }

        [Fact]
        public async Task Allocate_AvailableResource_NotifiesOwner()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource
            {
                Id = 1,
                Name = "Aggregat",
                Quantity = 2,
                IsAvailable = true,
                AvailableTo = DateTime.UtcNow.AddDays(7),
                UserId = "eier-1",
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var notifications = new FakeNotificationRepository();
            var controller = new NeedController(needs, resources, new FakeAllocationRepository(), notifications, new FakeUserRepository());

            await controller.Allocate(1, 1, 1);

            var notification = Assert.Single(notifications.Notifications);
            Assert.Equal("eier-1", notification.UserId);
            Assert.Contains("Aggregat", notification.Message);
            Assert.Contains("Vann", notification.Message);
        }

        [Fact]
        public async Task Allocate_ResourceWithoutOwner_SendsNoNotification()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource
            {
                Id = 1,
                Name = "Aggregat",
                Quantity = 2,
                IsAvailable = true,
                AvailableTo = DateTime.UtcNow.AddDays(7),
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var notifications = new FakeNotificationRepository();
            var controller = new NeedController(needs, resources, new FakeAllocationRepository(), notifications, new FakeUserRepository());

            await controller.Allocate(1, 1, 1);

            Assert.Empty(notifications.Notifications);
        }

        [Fact]
        public async Task Deallocate_NotifiesOwner()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.Assigned,
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource
            {
                Id = 1,
                Name = "Aggregat",
                Quantity = 1,
                IsAvailable = false,
                UserId = "eier-1",
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            var allocationId = (await allocations.GetAllAsync()).Single().Id;
            var notifications = new FakeNotificationRepository();
            var controller = new NeedController(needs, resources, allocations, notifications, new FakeUserRepository());

            await controller.Deallocate(allocationId, needId: 1);

            var notification = Assert.Single(notifications.Notifications);
            Assert.Equal("eier-1", notification.UserId);
            Assert.Contains("levert tilbake", notification.Message);
        }

        [Fact]
        public async Task Resolve_AssignedNeed_NotifiesEachOwner()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need
            {
                Id = 1,
                Name = "Vann",
                Status = EntryStatus.Assigned,
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource
            {
                Id = 1,
                Name = "Aggregat",
                Quantity = 1,
                IsAvailable = false,
                UserId = "eier-1",
                Coords = new Coordinates(58.1467, 7.9956)
            });
            resources.Resources.Add(new Resource
            {
                Id = 2,
                Name = "Vannkanne",
                Quantity = 1,
                IsAvailable = false,
                UserId = "eier-2",
                Coords = new Coordinates(58.1467, 7.9956)
            });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 2, Quantity = 1 });
            var notifications = new FakeNotificationRepository();
            var controller = new NeedController(needs, resources, allocations, notifications, new FakeUserRepository());

            await controller.Resolve(1);

            Assert.Equal(2, notifications.Notifications.Count);
            Assert.Contains(notifications.Notifications, n => n.UserId == "eier-1");
            Assert.Contains(notifications.Notifications, n => n.UserId == "eier-2");
        }

        [Fact]
        public async Task Delete_NeedWithAllocations_NotifiesOwnerAndFreesResource()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Status = EntryStatus.Assigned, Coords = new Coordinates(58.1467, 7.9956) });
            var resources = new FakeResourceRepository();
            resources.Resources.Add(new Resource { Id = 1, Name = "Aggregat", Quantity = 1, IsAvailable = false, UserId = "eier-1", Coords = new Coordinates(58.1467, 7.9956) });
            var allocations = new FakeAllocationRepository();
            await allocations.AddAsync(new Allocation { NeedId = 1, ResourceId = 1, Quantity = 1 });
            var notifications = new FakeNotificationRepository();
            var controller = new NeedController(needs, resources, allocations, notifications, new FakeUserRepository());

            await controller.Delete(1);

            Assert.Empty(await allocations.GetAllAsync());
            Assert.True(resources.Resources.Single().IsAvailable);
            var notification = Assert.Single(notifications.Notifications);
            Assert.Equal("eier-1", notification.UserId);
            Assert.Contains("slettet", notification.Message);
        }

        [Fact]
        public async Task Delete_NeedWithoutAllocations_SendsNoNotification()
        {
            var needs = new FakeNeedRepository();
            needs.Needs.Add(new Need { Id = 1, Name = "Vann", Coords = new Coordinates(58.1467, 7.9956) });
            var notifications = new FakeNotificationRepository();
            var controller = new NeedController(needs, new FakeResourceRepository(), new FakeAllocationRepository(), notifications, new FakeUserRepository());

            await controller.Delete(1);

            Assert.Empty(notifications.Notifications);
        }

        private sealed class EmptyTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

            public void SaveTempData(HttpContext context, IDictionary<string, object> values)
            {
            }
        }
    }
}