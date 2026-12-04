// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;
using NUnit.Framework;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task PhotoQuizCanBeGroupedImportedAndGradedPrivately()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-quizzes-");
            using TestOpenIdProvider provider = new();
            try
            {
                await using LectoryFactory factory = new(provider,media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                await ConfigureOpenIdAsync(admin,true);
                JsonElement owner = await SessionAsync(admin);
                byte[] avif = await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory,"Media","answer.avif"));
                using HttpResponseMessage course = await SendAsync(admin,owner,HttpMethod.Post,"/api/library/categories",
                    new { title="Imaging",coverData=Convert.ToBase64String(avif) });
                course.EnsureSuccessStatusCode();
                Guid courseId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                string root = $"/api/library/categories/{courseId}";
                using HttpResponseMessage cover = await admin.GetAsync(root+"/cover");
                Assert.That(cover.Content.Headers.ContentType?.MediaType,Is.EqualTo("image/avif"));
                byte[] definition = JsonSerializer.SerializeToUtf8Bytes(new { title="Choose the image", questions=new[] {
                    new { text="Select both matches",image="images/one.avif",choices=new[] { new {image="images/one.avif"}, new {image="images/one.avif"},new {image="images/one.avif"} },correct=new[]{0,2} } } });
                using MemoryStream bytes = new();
                using (ZipArchive archive = new(bytes,ZipArchiveMode.Create,true))
                {
                    await using (Stream manifest = await archive.CreateEntry("quiz.json").OpenAsync()) { await manifest.WriteAsync(definition); }
                    await using Stream image = await archive.CreateEntry("images/one.avif").OpenAsync();
                    await image.WriteAsync(avif);
                }
                using MultipartFormDataContent form = new();
                form.Add(new ByteArrayContent(bytes.ToArray()),"file","quiz.zip");
                using HttpRequestMessage import = new(HttpMethod.Post,root+"/quizzes") { Content=form };
                import.Headers.Add("X-CSRF-Token",owner.GetProperty("requestToken").GetString());
                using HttpResponseMessage imported = await admin.SendAsync(import);
                imported.EnsureSuccessStatusCode();
                Guid lessonId = (await imported.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                using HttpResponseMessage block=await SendAsync(admin,owner,HttpMethod.Post,root+"/blocks",new { title="Diagnostics",position=1,lessonIds=new[]{lessonId} });
                block.EnsureSuccessStatusCode();
                CourseShelfDto shelf=(await admin.GetFromJsonAsync<CourseShelfDto>(root))!;
                Assert.That(shelf.Lessons.Single().BlockId,Is.EqualTo(shelf.Blocks.Single().Id));
                using HttpClient reader=factory.CreateBrowser();
                await CompleteOpenIdAsync(reader,provider,"quiz-reader","learner");
                JsonElement learner=await SessionAsync(reader);
                string quiz=$"/api/library/lessons/{lessonId}/quiz/{shelf.Lessons[0].QuizVersion}";
                JsonElement question=(await reader.GetFromJsonAsync<JsonElement>(quiz))[0];
                Assert.That(question.GetProperty("multiple").GetBoolean(),Is.True);
                Assert.That(question.TryGetProperty("correct",out _),Is.False);
                using HttpResponseMessage key=await reader.GetAsync(quiz+"/document");
                Assert.That(key.StatusCode,Is.EqualTo(HttpStatusCode.Forbidden));
                using HttpResponseMessage photo=await reader.GetAsync(quiz+"/image?name=images%2Fone.avif");
                Assert.That(await photo.Content.ReadAsByteArrayAsync(),Is.EqualTo(avif));
                using HttpResponseMessage wrong=await SendAsync(reader,learner,HttpMethod.Post,quiz+"/grade",new[]{new[]{0}});
                Assert.That((await wrong.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("correct").GetInt32(),Is.Zero);
                Assert.That(await reader.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"),Is.Empty);
                using HttpResponseMessage right=await SendAsync(reader,learner,HttpMethod.Post,quiz+"/grade",new[]{new[]{2,0}});
                right.EnsureSuccessStatusCode();
                Assert.That((await reader.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"))!.Single().Percent,Is.EqualTo(100));
                Assert.That(await admin.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"),Is.Empty);
                using HttpResponseMessage removed=await SendAsync(admin,owner,HttpMethod.Delete,root+"/blocks/"+shelf.Blocks[0].Id);
                removed.EnsureSuccessStatusCode();
                Assert.That((await reader.GetFromJsonAsync<CourseShelfDto>(root))!.Lessons.Single().BlockId,Is.Null);
            }
            finally { media.Delete(recursive:true); }
        }
    }
}
