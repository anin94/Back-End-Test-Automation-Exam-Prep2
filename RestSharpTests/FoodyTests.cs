using System;
using System.Net;
using System.Text.Json;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using FoodySystemExamPrep2.Models;


namespace RestSharpTests;

[TestFixture]
public class Tests

{

    private RestClient _client;
    private const string BaseUrl = "http://144.91.123.158:81/";
    private static string lastCreatedFoodId;
    private const string staticToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJKd3RTZXJ2aWNlQWNjZXNzVG9rZW4iLCJqdGkiOiJhMjlkMjZhYi1lMzAwLTQ0YmMtOTEyZi1lZjQ4NTZkMTU5NTEiLCJpYXQiOiIxMi8xNi8yMDI2IDEyOjA3OjU5IiwiVXNlcklkIjoiNzZmODNjOTUtNTE5OS00Mzg3LTRkMzgtMDhkZjVhMDM4MmI5IiwiRW1haWwiOiJhbmkwOTg3NkBleGFtcGxlLmNvbSIsIlVzZXJOYW1lIjoiYW5pMDk4NzYiLCJleHAiOjE3OTc0NDQ0NzksImlzcyI6IkZvb2R5X0FwcF9Tb2Z0VW5pIiwiYXVkIjoiRm9vZHlfV2ViQVBJX1NvZnRVbmkifQ.h7-p54t7E0DQ95OBSaE7UFa9gmk-bu4YCIC6D6qfEYU";
    private const string loginUserName = "ani09876";
    private const string loginPass = "123456789";

    [OneTimeSetUp]
    public void SetUp()
    {
        string jwtToken;

        if (!string.IsNullOrEmpty(staticToken))
        {
            jwtToken = staticToken;
        }
        else
        {
            jwtToken = GetJwtToken(loginUserName, loginPass);
        }

        var options = new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(jwtToken)
        };
        _client = new RestClient(options);
    }

    private string GetJwtToken(string username, string password)
    {
        // Implement the logic to retrieve the JWT 
        // token using the provided username and password

        var tempClient = new RestClient(BaseUrl);
        var request = new RestRequest("api/User/Authentication", Method.Post);
        request.AddJsonBody(new { username, password });

        var response = tempClient.Execute(request);
        if (response.StatusCode == HttpStatusCode.OK)
        {
            var content = JsonSerializer.Deserialize<JsonElement>(response.Content);

            var token = content.GetProperty("accessToken").GetString();

            if (!string.IsNullOrEmpty(token))
            {
                return token;
            }
            else
            {
                throw new InvalidOperationException("JWT token is null or empty.");
            }
        }
        else
        {
            throw new InvalidOperationException($"Failed to get JWT token. Status code: {response.StatusCode}");
        }
    }

    // Tests

    [Order(1)]
    [Test]

    public void CreateNewFoodWithRequiredFields()
    {
        //Arrange - Създаваш нова инстанция на класа FoodDTO и 
        // задаваш данните за храната, която искаш да създадеш.
        var newFood = new FoodDTO
        {
            Name = "Test Food",
            Description = "This is a test food item.",
            Url = ""
        };

        //- Създаваш POST заявка към съответния endpoint.
        // Сериализираш C# обекта в JSON и го добавяш към Request Body чрез AddJsonBody().
        var request = new RestRequest("api/Food/Create", Method.Post);
        request.AddJsonBody(newFood);

        //Act
        var response = _client.Execute(request);

        //Assert
        // Assert that the response status code is Created (201).
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"Expected status code 201 Created, but got {response.StatusCode}.");

        //Assert that the response body contains a foodId property.
        Assert.That(response.Content, Does.Contain("foodId"), "Response body does not contain 'foodId' property.");

        //Store the foodId of the created food in a static member of the test class to maintain its value between test runs.
        var responseData = JsonSerializer.Deserialize<ApiResponseDTO>(
    response.Content); // Deserialize the response content into an ApiResponseDTO object in order to get the info what is the foodId of the created food.
                       //  The ApiResponseDTO class is used to represent the structure of the response data, which contains the foodId property, or descpription of the created food item.
                       //  The foodId is then extracted from the deserialized object and stored in the lastCreatedFoodId static member for later use in other tests or assertions.

        var foodId = responseData.Id;

        lastCreatedFoodId = foodId;

    }

    [Order(2)]
    [Test]

    public void EditTitleOfCreatedFood()
    {
        var editedFood = new[]
        {
           new
            {
           op = "replace",
           path = "/name",
           value = "Edited Test Food" }
       };

        var request = new RestRequest($"api/Food/Edit/{lastCreatedFoodId}", Method.Patch);
        request.AddJsonBody(editedFood, "application/json-patch+json");

        var response = _client.Execute(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"Expected status code 200 OK, but got {response.StatusCode}.");

        var responseData = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

        Assert.That(responseData.Msg, Is.EqualTo("Successfully edited"), "Response message does not match expected value.");

    }

    [Order(3)]
    [Test]
    public void GetAllFoodsTest()
    {
        var request = new RestRequest("api/Food/All", Method.Get);

        var response = _client.Execute(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"Expected status code 200 OK, but got {response.StatusCode}.");

        var responseItems = JsonSerializer.Deserialize<List<FoodDTO>>(response.Content);

        Assert.That(responseItems, Is.Not.Null, "Response items are null.");
        Assert.That(responseItems.Count, Is.GreaterThan(0), "Response items count is not greater than 0.");
    }

    [Order(4)]
    [Test]
    public void DeleteEditedFood()
    {
        var request = new RestRequest($"api/Food/Delete/{lastCreatedFoodId}", Method.Delete);

        var response = _client.Execute(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"Expected status code 200 OK, but got {response.StatusCode}.");

        var responseData = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

        Assert.That(responseData.Msg, Is.EqualTo("Deleted successfully!"), "Response message does not match expected value.");
    }

    [Order(5)]
    [Test]

    public void CreateFoodWithoutRequiredFields()
    {
        var newFood = new FoodDTO
        {
            Name = "",
            Description = ""
        };

        var request = new RestRequest("api/Food/Create", Method.Post);
        request.AddJsonBody(newFood);

        var response = _client.Execute(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"Expected status code 400 Bad Request, but got {response.StatusCode}.");

    }


    [Order(6)]
    [Test]

    public void EditFoodWithInvalidId()
    {
        var editedFood = new[]
        {
            new
            {
                op = "replace",
                path = "/name",
                value = "Edited Test Food"
            }
        };

        var invalidFoodId = "invalid-id";
        var request = new RestRequest($"api/Food/Edit/{invalidFoodId}", Method.Patch);
        request.AddJsonBody(editedFood, "application/json-patch+json");

        var response = _client.Execute(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), $"Expected status code 404 Not Found, but got {response.StatusCode}.");

        var responseData = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

        Assert.That(responseData.Msg, Is.EqualTo("No food revues..."), "Response message does not match expected value.");
    }

    [Order(7)]
    [Test]
    public void DeleteFoodWithInvalidId()
    {
        var invalidFoodId = "invalid-id";
        var request = new RestRequest($"api/Food/Delete/{invalidFoodId}", Method.Delete);

        var response = _client.Execute(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"Expected status code 400 Bad Request, but got {response.StatusCode}.");

        var responseData = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

        Assert.That(responseData.Msg, Is.EqualTo("Unable to delete this food revue!"), "Response message does not match expected value.");
    }




    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
    }

}