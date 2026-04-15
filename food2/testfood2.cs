

using System;
using System.Net;
using System.Text.Json;
using RestSharp;
using RestSharp.Authenticators;
using food2.Models;



namespace food2

{
    [TestFixture]
    public class Tests
    {
        private RestClient client;
        private static string lastCreatedFoodId;

        private const string BaseUrl = "http://144.91.123.158:81";
        private const string StaticToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJKd3RTZXJ2aWNlQWNjZXNzVG9rZW4iLCJqdGkiOiJlYTFiOWMyNS1mZGFkLTQwZDgtOTcxNy1iOTVhYTk4Mjk2MWUiLCJpYXQiOiIwNC8xNS8yMDI2IDExOjQ0OjU3IiwiVXNlcklkIjoiMDYyNmU1YjktZjM3NC00NGYzLTc0NTUtMDhkZTc2OGU4Zjk3IiwiRW1haWwiOiJ0b3ZhQGFidi5iZyIsIlVzZXJOYW1lIjoidG92YSIsImV4cCI6MTc3NjI3NTA5NywiaXNzIjoiRm9vZHlfQXBwX1NvZnRVbmkiLCJhdWQiOiJGb29keV9XZWJBUElfU29mdFVuaSJ9.XkZwLqfE47NrSH7x6MssaIur5Bx-mzDMGxvss1pwon8";

        private const string LoginEmail = "tova@abv.bg";
        private const string LoginPassword = "123456";

        [OneTimeSetUp]
        public void Setup()
        {
            string jwtToken;

            if (!string.IsNullOrWhiteSpace(StaticToken))
            {
                jwtToken = StaticToken;
            }
            else
            {
                jwtToken = GetJwtToken(LoginEmail, LoginPassword);
            }

            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(jwtToken)
            };

            this.client = new RestClient(options);
        }

        private string GetJwtToken(string email, string password)
        {
            var tempClient = new RestClient(BaseUrl);
            var request = new RestRequest("/api/User/Authentication", Method.Post);
            request.AddJsonBody(new { email, password });

            var response = tempClient.Execute(request);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var content = JsonSerializer.Deserialize<JsonElement>(response.Content);
                var token = content.GetProperty("accessToken").GetString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("Token not found in the response.");
                }
                return token;
            }
            else
            {
                throw new InvalidOperationException($"Failed to authenticate. Status code: {response.StatusCode}, Response: {response.Content}");
            }
        }

        [Order(1)]
        [Test]
        public void CreateFood_WithRequiredFIelds_ShouldReturnSuccess()
        {
            var foodData = new FoodDTO
            {
                Name = "Test food",
                Description = "This is a test food description.",
                Url = ""
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(foodData);

            var response = this.client.Execute(request);

            var createResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), "Expected status code 201 Created.");
           
            lastCreatedFoodId = createResponse.FoodId;

        }

        [Order(2)]
        [Test]

        public void EditExistingFood_ShouldReturnSuccess()
        {
            var request = new RestRequest("/api/Food/Edit", Method.Patch);

            request.AddQueryParameter("FoodId", lastCreatedFoodId);

            request.AddJsonBody(new[]
            {
        new
        {
            path = "/name",
            op = "replace",
            value = "new food description2"
        }
    });

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Order(3)]
        [Test]
        public void GetAllFoods_ShouldReturnSuccess()
        {
            var request = new RestRequest("/api/Food/All", Method.Get);
            var response = this.client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK.");

            var responseItems = JsonSerializer.Deserialize<List<ApiResponseDTO>>(response.Content);

            
            Assert.That(responseItems, Is.Not.Empty);
            Assert.That(responseItems, Is.Not.Null);


        }

        

        [Order(4)]
        [Test]

        public void DeleteFood_ShouldReturnSuccess()
        {
            var request = new RestRequest("/api/Food/Delete", Method.Delete);
            request.AddQueryParameter("FoodId", lastCreatedFoodId);
            var response = this.client.Execute(request);


            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK.");
            var responseItems = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(responseItems.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Order(5)]
        [Test]
        public void CreateFood_WithMissingRequiredFields_ShouldReturnBadRequest()
        {
            var foodData = new FoodDTO
            {
                Name = "",
                Description = "This is a test fod description.",
                Url = ""
            };
            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(foodData);

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Expected status code 400 Bad Request.");
        }

        [Order(6)]
        [Test]

        public void EditNonExistingFood_ShouldReturnNotFound()
        {
            string nonExistingFoodId = "9999999";
            
            var editRequestData = new[]
                {
                    new
                    {
                    path = "/name",
                    op = "replace",
                    value = "new food description2"
                    }
                };
            var request = new RestRequest("/api/Food/Edit", Method.Patch);
            request.AddQueryParameter("FoodId", nonExistingFoodId);
            request.AddJsonBody(editRequestData);

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "Expected status code 404 Not found.");
            Assert.That(response.Content, Is.EqualTo("No food revues..."));
        }

        [Order(7)]
        [Test]

        public void DeleteNonExistingFood_ShouldReturnNotFound()
        {
            string nonExistingFoodId = "9999999";

            var request = new RestRequest("/api/Food/Delete", Method.Delete);
            request.AddQueryParameter("foodId", nonExistingFoodId);
            var response = this.client.Execute(request);


            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "Expected status code 404 Notfound.");
            Assert.That(response.Content, Is.EqualTo("No food revues..."));
        }

        [Test]
        public void TestToFail()
        {
            string nonExistingFoodId = "9999999";

            var request = new RestRequest("/api/Food/Delete", Method.Delete);
            request.AddQueryParameter("foodId", nonExistingFoodId);
            var response = this.client.Execute(request);



            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK.");

        }



        [OneTimeTearDown]
        public void TearDown()
        {
            this.client?.Dispose();
        }
    }
}