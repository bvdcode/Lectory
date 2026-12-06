// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task CourseFavoritesArePersonalAndRemovedWithTheCourse()
        {
            const string favorites = "/api/library/favorites";
            using TestOpenIdProvider provider = new();
            await using LectoryFactory factory = new(provider);
            using HttpClient admin = factory.CreateBrowser();
            await ConfigureOpenIdAsync(admin, allowRegistration: true);
            JsonElement owner = await SessionAsync(admin);
            using HttpResponseMessage course = await SendAsync(admin, owner, HttpMethod.Post, "/api/library/categories",
                new { title = "Rendering" });
            Guid courseId = await ResultIdAsync(course);
            string bookmark = $"{favorites}/{courseId}";

            using HttpClient anonymous = factory.CreateBrowser();
            using HttpResponseMessage privateList = await anonymous.GetAsync(favorites);
            Assert.That(privateList.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            using HttpResponseMessage privateWrite = await anonymous.PutAsync(bookmark, null);
            Assert.That(privateWrite.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

            using HttpClient member = factory.CreateBrowser();
            await CompleteOpenIdAsync(member, provider, "favorite-reader", "reader");
            JsonElement viewer = await SessionAsync(member);
            using HttpResponseMessage invalid = await member.PutAsync(bookmark, null);
            Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            using HttpResponseMessage missing = await SendAsync(member, viewer, HttpMethod.Put, $"{favorites}/{Guid.NewGuid()}");
            Assert.That(missing.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(await member.GetFromJsonAsync<Guid[]>(favorites), Is.Empty);

            HttpResponseMessage[] writes = await Task.WhenAll(
                SendAsync(member, viewer, HttpMethod.Put, bookmark),
                SendAsync(member, viewer, HttpMethod.Put, bookmark));
            foreach (HttpResponseMessage write in writes)
            {
                using (write)
                {
                    Assert.That(write.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                }
            }
            Assert.That(await member.GetFromJsonAsync<Guid[]>(favorites), Is.EqualTo(new[] { courseId }));
            Assert.That(await admin.GetFromJsonAsync<Guid[]>(favorites), Is.Empty);

            using HttpResponseMessage ownerSaved = await SendAsync(admin, owner, HttpMethod.Put, bookmark);
            Assert.That(ownerSaved.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            using HttpResponseMessage memberRemoved = await SendAsync(member, viewer, HttpMethod.Delete, bookmark);
            Assert.That(memberRemoved.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await member.GetFromJsonAsync<Guid[]>(favorites), Is.Empty);
            Assert.That(await admin.GetFromJsonAsync<Guid[]>(favorites), Is.EqualTo(new[] { courseId }));

            using HttpResponseMessage courseRemoved = await SendAsync(admin, owner, HttpMethod.Delete, $"/api/library/categories/{courseId}");
            Assert.That(courseRemoved.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await admin.GetFromJsonAsync<Guid[]>(favorites), Is.Empty);
        }
    }
}
