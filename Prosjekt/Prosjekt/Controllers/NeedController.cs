using Microsoft.AspNetCore.Mvc;
using Prosjekt.DataAccess.Repositories;
using Prosjekt.Models.Entities;
using Prosjekt.Models.ViewModels;
using Prosjekt.Models.Authorization;
using Prosjekt.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Prosjekt.Utils;
using System.Security.Claims;
using NetTopologySuite.Features;
using System.Globalization;

namespace Prosjekt.Controllers
{
    /// <summary>
    /// Registrering, oversikt, endring og tildeling av behov. Bare for admin og koordinator, unntatt GetInformation.
    /// </summary>
    [Authorize(Roles = RoleNames.AdminOrCoordinator)]
    public class NeedController : Controller
    {
        private readonly INeedRepository _repo;
        private readonly IResourceRepository _resourceRepo;
        private readonly IAllocationRepository _allocationRepo;
        private readonly INotificationRepository _notificationRepo;
        private readonly IUserRepository _userRepo;

        public NeedController(INeedRepository repo, IResourceRepository resourceRepo, IAllocationRepository allocationRepo,
            INotificationRepository notificationRepo, IUserRepository userRepo)
        {
            _repo = repo;
            _resourceRepo = resourceRepo;
            _allocationRepo = allocationRepo;
            _notificationRepo = notificationRepo;
            _userRepo = userRepo;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(new NeedCreatorViewModel());
        }

        /// <summary>
        /// Oppretter alle behovene i listen. Posisjon, viktighet og frist er felles, og tomme rader hoppes over.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create(NeedCreatorViewModel model)
        {
            if (model.NeedList is null)
            {
                model.NeedList = new List<NeedViewModel> { new() };
                ModelState.AddModelError(nameof(model.NeedList), "Du må legge til minst ett behov.");
                return View("Index", model);
            }

            /// <summary>
            /// Radene sender ikke egen tidsfrist, bare den felles fristen.
            /// Derfor fjerner vi valideringen på Deadline for hver rad, ellers vil det alltid feile.
            /// Dette må skje før ModelState.IsValid sjekkes.
            /// </summary>

            for (int i = 0; i < model.NeedList.Count; i++)
            {
                ModelState.Remove($"NeedList[{i}].Deadline");
            }

            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            if (!model.NeedList.Any(n => !string.IsNullOrWhiteSpace(n.Name)))
            {
                ModelState.AddModelError("", "Du må fylle ut minst ett behov.");
                return View("Index", model);
            }

            if (!model.Latitude.HasValue || !model.Longitude.HasValue)
            {
                ModelState.AddModelError("", "Du må velge et punkt på kartet.");
                return View("Index", model);
            }

            var coords = new Coordinates(model.Latitude.Value, model.Longitude.Value);
            if (!coords.IsValid())
            {
                ModelState.AddModelError("", "De oppgitte koordinatene er ugyldige.");
                return View("Index", model);
            }

            if (!model.Deadline.HasValue)
            {
                ModelState.AddModelError(nameof(model.Deadline), "En tidsfrist må registreres.");
                return View("Index", model);
            }

            if (model.Importance == ImportanceLevel.Undefined)
            {
                ModelState.AddModelError(nameof(model.Importance), "Du må velge om behovet er akutt eller planlagt.");
                return View("Index", model);
            }

            if (!string.IsNullOrWhiteSpace(model.AreaGeoJson) && GeoJson.ParseArea(model.AreaGeoJson) == null)
            {
                ModelState.AddModelError(nameof(model.AreaGeoJson), "Området på kartet er ugyldig. Tegn det på nytt.");
                return View("Index", model);
            }

            foreach (var baseNeed in model.NeedList.Where(n => !string.IsNullOrWhiteSpace(n.Name)))
            {
                var needEntity = new Need
                {
                    Name = baseNeed.Name,
                    Description = baseNeed.Description ?? string.Empty,
                    Category = baseNeed.Type.ToString(),
                    PhoneNumber = baseNeed.Phone ?? string.Empty,
                    Priority = model.Importance.ToString(),
                    NeededBy = NorwegianTime.ToUtc(baseNeed.Deadline ?? model.Deadline.Value),
                    Coords = coords,
                    AreaGeoJson = model.AreaGeoJson,
                    AreaSquareMeters = model.AreaSquareMeters,
                    PerimeterMeters = model.PerimeterMeters,
                    UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                };

                await _repo.AddAsync(needEntity);
            }

            return View("Create", model);
        }

        [HttpGet]
        public async Task<IActionResult> Overview()
        {
            var needEntities = (await _repo.GetAllAsync()).ToList();
            var reporterNames = await _userRepo.GetFullNamesAsync(needEntities.Select(n => n.UserId));

            return View(needEntities
                .Select(n => ToViewModel(n, n.UserId != null ? reporterNames.GetValueOrDefault(n.UserId) : null))
                .ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var need = await _repo.GetByIdAsync(id);
            if (need == null) return NotFound();

            return View(ToViewModel(need));
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, NeedViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!model.Latitude.HasValue || !model.Longitude.HasValue)
            {
                ModelState.AddModelError("", "Du må velge et punkt på kartet.");
                return View(model);
            }

            var coords = new Coordinates(model.Latitude.Value, model.Longitude.Value);
            if (!coords.IsValid())
            {
                ModelState.AddModelError("", "De oppgitte koordinatene er ugyldige.");
                return View(model);
            }

            if (!model.Deadline.HasValue)
            {
                ModelState.AddModelError(nameof(model.Deadline), "En tidsfrist må registreres.");
                return View(model);
            }

            if (model.Importance == ImportanceLevel.Undefined)
            {
                ModelState.AddModelError(nameof(model.Importance), "Du må velge om behovet er akutt eller planlagt.");
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(model.AreaGeoJson) && GeoJson.ParseArea(model.AreaGeoJson) == null)
            {
                ModelState.AddModelError(nameof(model.AreaGeoJson), "Området på kartet er ugyldig. Tegn det på nytt.");
                return View(model);
            }

            var existingNeed = await _repo.GetByIdAsync(id);

            if (existingNeed == null)
            {
                return NotFound();
            }

            if (!EntryStatusFlow.CanMove(existingNeed.Status, model.Status))
            {
                ModelState.AddModelError(nameof(model.Status),
                    "Status kan bare flyttes ett steg om gangen.");
                return View(model);
            }

            /// <summary>
            /// Tildelt betyr at behovet har ressurser. Skal det tilbake til Vurderes,
            /// må ressursene leveres tilbake først, så ingen tildeling forsvinner ubemerket.
            /// </summary>
            if (existingNeed.Status == EntryStatus.Assigned && model.Status == EntryStatus.UnderReview
                && (await _allocationRepo.GetByNeedAsync(id)).Any())
            {
                ModelState.AddModelError(nameof(model.Status),
                    "Behovet har tildelte ressurser. Lever dem tilbake under «Finn ressurser» før du setter det til Vurderes.");
                return View(model);
            }

            /// <summary>
            /// Tildelt settes når ressurser tildeles under «Finn ressurser». Uten tildelinger
            /// ville behovet stått som Tildelt selv om ingen ressurs er på vei.
            /// </summary>
            if (model.Status == EntryStatus.Assigned && existingNeed.Status != EntryStatus.Assigned
                && !(await _allocationRepo.GetByNeedAsync(id)).Any())
            {
                ModelState.AddModelError(nameof(model.Status), existingNeed.Status == EntryStatus.Resolved
                    ? "Behovet er løst. Gjenåpne det under «Finn ressurser» og tildel ressurser der."
                    : "Behovet har ingen tildelte ressurser. Tildel ressurser under «Finn ressurser», så blir det satt til Tildelt.");
                return View(model);
            }

            var blirLost =existingNeed.Status != EntryStatus.Resolved && model.Status == EntryStatus.Resolved;

            existingNeed.Name = model.Name;
            existingNeed.Description = model.Description;
            existingNeed.PhoneNumber = model.Phone;
            existingNeed.Category = model.Type.ToString();
            existingNeed.Priority = model.Importance.ToString();
            existingNeed.NeededBy = NorwegianTime.ToUtc(model.Deadline.Value);
            existingNeed.Status = model.Status;
            existingNeed.Coords = coords;
            existingNeed.AreaGeoJson = model.AreaGeoJson;
            existingNeed.AreaSquareMeters = model.AreaSquareMeters;
            existingNeed.PerimeterMeters = model.PerimeterMeters;

            await _repo.UpdateAsync(existingNeed);

            /// <summary>
            /// Samme som «Marker som løst»: ressursene leveres tilbake og eierne får beskjed
            /// </summary>
            if (blirLost)
            {
                await ReleaseAllocationsAsync(id, $"er levert tilbake. Behovet «{existingNeed.Name}» er løst.");
            }

            return RedirectToAction(nameof(Overview));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            /// <summary>
            /// Må hentes før sletting, ellers vet vi ikke hvilke ressurser som var tildelt
            /// </summary>
            var need = await _repo.GetByIdAsync(id);
            var allocations = await _allocationRepo.GetByNeedAsync(id);

            await _repo.DeleteAsync(id);
            await _allocationRepo.DeleteByNeedAsync(id);

            foreach (var resourceId in allocations.Select(a => a.ResourceId).Distinct())
            {
                await UpdateAvailabilityAsync(resourceId);

                var resource = await _resourceRepo.GetByIdAsync(resourceId);
                if (need != null && resource != null)
                {
                    await NotifyOwnerAsync(resource, $"er levert tilbake. Behovet «{need.Name}» ble slettet.");
                }
            }

            return RedirectToAction(nameof(Overview));
        }

        /// <summary>
        /// Data til kartet. [AllowAnonymous] opphever rollekravet, så alle innloggede kan se behovene.
        /// Den som ikke er logget inn, sendes til innlogging. Bare admin og koordinator får telefonnumrene.
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetInformation()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Challenge();
            }

            var canSeePhone = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Coordinator);
            var needs = await _repo.GetAllAsync();

            // Count distinct resources assigned to each need for the overview's action indicator.
            var allocatedResourceCounts = (await _allocationRepo.GetAllAsync())
                .GroupBy(a => a.NeedId)
                .ToDictionary(g => g.Key, g => g.Select(a => a.ResourceId).Distinct().Count());

            var collection = new FeatureCollection();
            foreach (var n in needs)
            {
                var geometry = GeoJson.AreaOrPoint(n.AreaGeoJson, n.Coords.Latitude, n.Coords.Longitude);
                collection.Add(new Feature(geometry, new AttributesTable
                {
                    { "id", n.Id },
                    { "name", n.Name },
                    { "phone", canSeePhone ? n.PhoneNumber : string.Empty },
                    { "description", n.Description },
                    { "type", Enum.TryParse<NeedType>(n.Category, out var cat)
                        ? cat : NeedType.Other },
                    { "importance", ParseImportance(n.Priority) },
                    { "status", n.Status },
                    { "latitude", n.Coords.Latitude },
                    { "longitude", n.Coords.Longitude },
                    { "areaSquareMeters", n.AreaSquareMeters },
                    { "deadline", n.NeededBy == default
                        ? string.Empty
                        : NorwegianTime.FromUtc(n.NeededBy).ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture) },
                    { "allocatedResources", allocatedResourceCounts.GetValueOrDefault(n.Id) }
                }));
            }

            return Json(collection);
        }

        /// <summary>
        /// Finner tilgjengelige ressurser i riktig kategori, med den nærmeste først.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Match(int id)
        {
            var need = await _repo.GetByIdAsync(id);

            if (need == null)
            {
                return NotFound();
            }

            var needType = Enum.TryParse<NeedType>(need.Category, out var nt)
                ? nt : NeedType.Other;

            var wanted = CategoryMatching.MatchingResources(needType);

            var all = (await _resourceRepo.GetAllAsync()).ToList();
            var allocations = (await _allocationRepo.GetAllAsync()).ToList();
            var ownerNames = await _userRepo.GetFullNamesAsync(all.Select(r => r.UserId));

            var matches = all
                .Where(r => r.IsAvailable && !r.IsExpired)
                .Where(r => Enum.TryParse<ResourceType>(r.Category, out var rt)
                            && wanted.Contains(rt))
                .Select(r => new ResourceMatchViewModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    Category = r.Category,
                    Quantity = r.Quantity,
                    PhoneNumber = r.PhoneNumber,
                    OwnerName = r.UserId != null ? ownerNames.GetValueOrDefault(r.UserId) : null,
                    Coords = r.Coords,
                    DistanceMeters = Distance.HaversineMeters(
                        need.Coords.Latitude, need.Coords.Longitude,
                        r.Coords.Latitude, r.Coords.Longitude),
                    Allocated = allocations.Where(a => a.ResourceId == r.Id).Sum(a => a.Quantity),
                    AllocatedToThisNeed = allocations.Where(a => a.ResourceId == r.Id && a.NeedId == id).Sum(a => a.Quantity)
                })
                .OrderBy(r => r.DistanceMeters)
                .ToList();

            var resourceNames = all.ToDictionary(r => r.Id, r => r.Name);

            ViewBag.Allocations = allocations
                .Where(a => a.NeedId == id)
                .Select(a => new AllocationViewModel
                {
                    Id = a.Id,
                    ResourceName = resourceNames.TryGetValue(a.ResourceId, out var n) ? n : "(ukjent ressurs)",
                    Quantity = a.Quantity
                })
                .ToList();

            ViewBag.NeedId = id;
            ViewBag.NeedName = need.Name;
            ViewBag.NeedStatus = need.Status;
            ViewBag.NeedLat = need.Coords.Latitude;
            ViewBag.NeedLng = need.Coords.Longitude;

            return View(matches);
        }

        [HttpPost]
        public async Task<IActionResult> Allocate(int needId, int resourceId, int quantity)
        {
            var need = await _repo.GetByIdAsync(needId);
            var resource = await _resourceRepo.GetByIdAsync(resourceId);
            if (need == null || resource == null)
            {
                return NotFound();
            }

            if (need.Status == EntryStatus.Resolved)
            {
                TempData["Error"] = "Behovet er løst. Gjenåpne det før du tildeler flere ressurser.";
                return RedirectToAction(nameof(Match), new { id = needId });
            }

            if (!resource.IsAvailable)
            {
                TempData["Error"] = $"{resource.Name} er ikke tilgjengelig.";
                return RedirectToAction(nameof(Match), new { id = needId });
            }

            if (resource.IsExpired)
            {
                TempData["Error"] = $"{resource.Name} er ikke tilgjengelig lenger. Tilgjengelighetsperioden er over.";
                return RedirectToAction(nameof(Match), new { id = needId });
            }

            /// <summary>
            /// Hvor mye av ressursen er allerede tildelt andre behov?
            /// </summary>
            var alle = await _allocationRepo.GetAllAsync();
            var taken = alle.Where(a => a.ResourceId == resourceId).Sum(a => a.Quantity);
            var available = resource.Quantity - taken;

            if (quantity < 1 || quantity > available)
            {
                TempData["Error"] = $"Kan ikke tildele {quantity} - bare {available} er ledig.";
                return RedirectToAction(nameof(Match), new { id = needId });
            }

            await _allocationRepo.AddAsync(new Allocation
            {
                NeedId = needId,
                ResourceId = resourceId,
                Quantity = quantity
            });

            await NotifyOwnerAsync(resource, $"ble tildelt behovet «{need.Name}» ({quantity} stk).");

            await UpdateAvailabilityAsync(resourceId);

            if (need.Status == EntryStatus.New || need.Status == EntryStatus.UnderReview)
            {
                need.Status = EntryStatus.Assigned;
                await _repo.UpdateAsync(need);
            }

            return RedirectToAction(nameof(Match), new { id = needId });
        }

        [HttpPost]
        public async Task<IActionResult> Deallocate(int allocationId, int needId)
        {
            var allocations = await _allocationRepo.GetByNeedAsync(needId);
            var allocation = allocations.FirstOrDefault(a => a.Id == allocationId);
            if (allocation is null)
            {
                return NotFound();
            }

            var resourceId = allocation.ResourceId;

            await _allocationRepo.DeleteAsync(allocationId);
            await UpdateAvailabilityAsync(resourceId);

            var need = await _repo.GetByIdAsync(needId);
            var resource = await _resourceRepo.GetByIdAsync(resourceId);
            if (need != null && resource != null)
            {
                await NotifyOwnerAsync(resource, $"er levert tilbake fra behovet «{need.Name}».");
            }

            /// <summary>
            /// Står behovet uten tildelinger, går det tilbake til Vurderes
            /// </summary>
            var igjen = await _allocationRepo.GetByNeedAsync(needId);
            if (!igjen.Any() && need != null && need.Status == EntryStatus.Assigned)
            {
                need.Status = EntryStatus.UnderReview;
                await _repo.UpdateAsync(need);
            }

            return RedirectToAction(nameof(Match), new { id = needId });
        }

        /// <summary>
        /// Setter behovet til Løst og leverer tildelte ressurser tilbake. Bare Tildelt kan gå videre dit.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Resolve(int id)
        {
            var need = await _repo.GetByIdAsync(id);
            if (need == null)
            {
                return NotFound();
            }

            if (!EntryStatusFlow.CanMove(need.Status, EntryStatus.Resolved))
            {
                TempData["Error"] = "Behovet må ha fått tildelt ressurser før det kan markeres som løst.";
                return RedirectToAction(nameof(Match), new { id });
            }

            need.Status = EntryStatus.Resolved;
            await _repo.UpdateAsync(need);

            await ReleaseAllocationsAsync(id, $"er levert tilbake. Behovet «{need.Name}» er løst.");

            return RedirectToAction(nameof(Overview));
        }

        [HttpPost]
        public async Task<IActionResult> Unresolve(int id)
        {
            var need = await _repo.GetByIdAsync(id);
            if (need == null)
            {
                return NotFound();
            }

            if (need.Status != EntryStatus.Resolved) return RedirectToAction(nameof(Overview));

            var allocations = await _allocationRepo.GetByNeedAsync(id);
            need.Status = allocations.Any() ? EntryStatus.Assigned : EntryStatus.UnderReview;

            await _repo.UpdateAsync(need);
            return RedirectToAction(nameof(Overview));
        }

        private static NeedViewModel ToViewModel(Need n, string? reportedBy = null) => new()
        {
            Id = n.Id,
            Name = n.Name,
            Description = n.Description,
            Phone = n.PhoneNumber,
            ReportedBy = reportedBy,
            Type = Enum.TryParse<NeedType>(n.Category, out var cat) ? cat : NeedType.Other,
            Importance = ParseImportance(n.Priority),
            Deadline = NorwegianTime.FromUtc(n.NeededBy),
            Status = n.Status,
            Latitude = n.Coords.Latitude,
            Longitude = n.Coords.Longitude,
            AreaGeoJson = n.AreaGeoJson,
            AreaSquareMeters = n.AreaSquareMeters,
            PerimeterMeters = n.PerimeterMeters
        };


        /// <summary>
        /// Gamle eller ukjente verdier i databasen vises som planlagt, ikke som akutt.
        /// </summary>
        private static ImportanceLevel ParseImportance(string priority) =>
            Enum.TryParse<ImportanceLevel>(priority, out var prio) && Enum.IsDefined(prio) && prio != ImportanceLevel.Undefined
                ? prio
                : ImportanceLevel.Planned;

        /// <summary>
        /// Sletter alle tildelingene til behovet, gjør ressursene ledige igjen og varsler eierne.
        /// </summary>
        private async Task ReleaseAllocationsAsync(int needId, string notificationText)
        {
            var allocations = await _allocationRepo.GetByNeedAsync(needId);
            await _allocationRepo.DeleteByNeedAsync(needId);

            foreach (var resourceId in allocations.Select(a => a.ResourceId).Distinct())
            {
                await UpdateAvailabilityAsync(resourceId);

                var resource = await _resourceRepo.GetByIdAsync(resourceId);
                if (resource != null)
                {
                    await NotifyOwnerAsync(resource, notificationText);
                }
            }
        }

        /// <summary>
        /// holder IsAvailable i takt med tildelingene.
        /// </summary>
        private async Task UpdateAvailabilityAsync(int resourceId)
        {
            var resource = await _resourceRepo.GetByIdAsync(resourceId);
            if (resource == null)
            {
                return;
            }

            var all = await _allocationRepo.GetAllAsync();
            var taken = all.Where(a => a.ResourceId == resourceId).Sum(a => a.Quantity);

            resource.IsAvailable = resource.Quantity - taken > 0;
            await _resourceRepo.UpdateAsync(resource);
        }

        /// <summary>
        /// Sender et varsel til den som eier ressursen. Gjør ingenting hvis ressursen ikke har en eier.
        /// </summary>
        private async Task NotifyOwnerAsync(Resource resource, string notificationText)
        {
            if (string.IsNullOrEmpty(resource.UserId))
            {
                return;
            }

            await _notificationRepo.AddAsync(new Notification
            {
                UserId = resource.UserId,
                Message = $"«{resource.Name}» {notificationText}"
            });
        }
    }
}
