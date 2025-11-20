using System.Linq; // Adicionar para usar Count
using System.Net;
using System.Text;
using System.Text.Json;
using ChecklistCSharp.Models;
using Microsoft.AspNetCore.Mvc;

namespace ChecklistCSharp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController(IHttpClientFactory httpClientFactory) : ControllerBase
    {
        private readonly HttpClient _httpClient = httpClientFactory.CreateClient("TestClient");

        [HttpGet("runall")]
        public async Task<IActionResult> RunAllTests()
        {
            // Mudar a lista para armazenar o tipo TestResult
            var results = new List<object>();

            // Test rota auth
            // Test rota auth
            results.Add(new { Section = "--- AuthController Tests ---" });

            // Testar REGISTER (POST api/auth/register)
            var registerData = new AuthRequest
            {
                Name = "TestUser",
                Email = "auth_test@example.com",
                Password = "TestPassword123",
            };
            var registerResponse = await PostJsonAsync("api/auth/register", registerData);
            var registerResult = await DeserializeResponse<LoginResponse>(registerResponse);
            results.Add(
                CreateResult(
                    "Auth Register",
                    registerResponse.IsSuccessStatusCode,
                    registerResponse.StatusCode,
                    registerResult
                )
            );

            // Testar LOGIN (POST api/auth/login)
            var loginData = new AuthRequest
            {
                Email = "auth_test@example.com",
                Password = "TestPassword123",
            };
            var loginResponse = await PostJsonAsync("api/auth/login", loginData);
            var loginResult = await DeserializeResponse<LoginResponse>(loginResponse);
            results.Add(
                CreateResult(
                    "Auth Login",
                    loginResponse.IsSuccessStatusCode,
                    loginResponse.StatusCode,
                    loginResult
                )
            );

            // Safely extract Token (handles JsonElement or typed object) and set auth header
            var loginToken = ExtractToken(loginResult);
            if (!string.IsNullOrEmpty(loginToken))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginToken);
            }

            // --- 1. SETUP DE DADOS DE TESTE ---
            var newTaskData = new TodoItem
            {
                Title = "Task para Teste CRUD",
                Description = "Descrição inicial",
                IsCompleted = false,
                DueDate = DateTime.Now.AddDays(7),
            };
            // Nota: Mudei para Name para refletir o uso no TestController anterior,
            // mas ajuste User model se o nome da propriedade for diferente (ex: Username)
            var newUserData = new User
            {
                Name = "UserParaTeste",
                Email = "test@example.com",
                Password = "SenhaTeste123",
            };

            int createdTaskId = -1;
            int createdUserId = -1;

            // --- 2. TESTE CRUD PARA TaskController ---
            results.Add(new { Section = "--- TaskController CRUD Test ---" }); // Mantido como separador

            // Testar CREATE (POST api/task)
            var createResponseTask = await PostJsonAsync("api/task", newTaskData);
            var createdTask = await DeserializeResponse<TodoItem>(createResponseTask);
            createdTaskId = createdTask?.Id ?? -1;
            results.Add(
                CreateResult(
                    "Task Create",
                    createResponseTask.IsSuccessStatusCode && createdTaskId > 0,
                    createResponseTask.StatusCode,
                    createdTask
                )
            );

            // Testar READ ALL (GET api/task)
            var getAllResponseTask = await _httpClient.GetAsync("api/task");
            var allTasks = await DeserializeResponse<List<TodoItem>>(getAllResponseTask);
            results.Add(
                CreateResult(
                    "Task ReadAll",
                    getAllResponseTask.IsSuccessStatusCode && (allTasks?.Count > 0),
                    getAllResponseTask.StatusCode,
                    new { Count = allTasks?.Count }
                )
            );

            // Testar UPDATE (PUT api/task/{id})
            var updatedTaskData = new TodoItem
            {
                Id = createdTaskId,
                Title = "Task Atualizada",
                Description = "Descrição atualizada",
                IsCompleted = true,
                DueDate = newTaskData.DueDate,
            };
            var updateResponseTask = await PutJsonAsync(
                $"api/task/{createdTaskId}",
                updatedTaskData
            );
            results.Add(
                CreateResult(
                    "Task Update",
                    updateResponseTask.IsSuccessStatusCode
                        && updateResponseTask.StatusCode == HttpStatusCode.NoContent,
                    updateResponseTask.StatusCode
                )
            );

            // Testar READ BY ID (GET api/task/{id}) para confirmar UPDATE
            var getByIdAfterUpdateResponseTask = await _httpClient.GetAsync(
                $"api/task/{createdTaskId}"
            );
            var fetchedUpdatedTask = await DeserializeResponse<TodoItem>(
                getByIdAfterUpdateResponseTask
            );
            bool updateConfirmedTask =
                fetchedUpdatedTask?.Title == updatedTaskData.Title
                && fetchedUpdatedTask?.IsCompleted == true;
            results.Add(
                CreateResult(
                    "Task ReadById (Update Check)",
                    updateConfirmedTask,
                    getByIdAfterUpdateResponseTask.StatusCode,
                    fetchedUpdatedTask
                )
            );

            // Testar DELETE (DELETE api/task/{id})
            var deleteResponseTask = await _httpClient.DeleteAsync($"api/task/{createdTaskId}");
            results.Add(
                CreateResult(
                    "Task Delete",
                    deleteResponseTask.IsSuccessStatusCode
                        && deleteResponseTask.StatusCode == HttpStatusCode.NoContent,
                    deleteResponseTask.StatusCode
                )
            );

            // Testar READ BY ID (GET api/task/{id}) para confirmar DELETE
            var getByIdAfterDeleteResponseTask = await _httpClient.GetAsync(
                $"api/task/{createdTaskId}"
            );
            results.Add(
                CreateResult(
                    "Task ReadById (Delete Check)",
                    getByIdAfterDeleteResponseTask.StatusCode == HttpStatusCode.NotFound,
                    getByIdAfterDeleteResponseTask.StatusCode
                )
            );

            var completedTaskData = new TodoItem
            {
                Title = "Tarefa Completa",
                Description = "Esta tarefa está completa",
                IsCompleted = true,
                DueDate = DateTime.Now.AddDays(3),
            };
            var createCompletedResponse = await PostJsonAsync("api/task", completedTaskData);
            results.Add(
                CreateResult(
                    "Task Create for Completed Test",
                    createCompletedResponse.IsSuccessStatusCode,
                    createCompletedResponse.StatusCode
                )
            );

            // --- 3. TESTE CRUD PARA UserController ---
            results.Add(new { Section = "--- UserController CRUD Test ---" }); // Mantido como separador

            // Testar CREATE (POST api/user)
            var createResponseUser = await PostJsonAsync("api/user", newUserData);
            var createdUser = await DeserializeResponse<User>(createResponseUser);
            createdUserId = createdUser?.Id ?? -1;
            results.Add(
                CreateResult(
                    "User Create",
                    createResponseUser.IsSuccessStatusCode && createdUserId > 0,
                    createResponseUser.StatusCode,
                    createdUser
                )
            );

            // Testar READ ALL (GET api/user)
            var getAllResponseUser = await _httpClient.GetAsync("api/user");
            var allUsers = await DeserializeResponse<List<User>>(getAllResponseUser);
            results.Add(
                CreateResult(
                    "User ReadAll",
                    getAllResponseUser.IsSuccessStatusCode && (allUsers?.Count > 0),
                    getAllResponseUser.StatusCode,
                    new { Count = allUsers?.Count }
                )
            );

            // Testar UPDATE (PUT api/user/{id})
            var updatedUserData = new User
            {
                Id = createdUserId,
                Name = "UserAtualizado",
                Email = "updated@example.com",
                Password = "SenhaAtualizada123",
            };
            var updateResponseUser = await PutJsonAsync(
                $"api/user/{createdUserId}",
                updatedUserData
            );
            results.Add(
                CreateResult(
                    "User Update",
                    updateResponseUser.IsSuccessStatusCode
                        && updateResponseUser.StatusCode == HttpStatusCode.NoContent,
                    updateResponseUser.StatusCode
                )
            );

            // Testar READ BY ID (GET api/user/{id}) para confirmar UPDATE
            var getByIdAfterUpdateResponseUser = await _httpClient.GetAsync(
                $"api/user/{createdUserId}"
            );
            var fetchedUpdatedUser = await DeserializeResponse<User>(
                getByIdAfterUpdateResponseUser
            );
            bool updateConfirmedUser = fetchedUpdatedUser?.Name == updatedUserData.Name;
            results.Add(
                CreateResult(
                    "User ReadById (Update Check)",
                    updateConfirmedUser,
                    getByIdAfterUpdateResponseUser.StatusCode,
                    fetchedUpdatedUser
                )
            );

            // Testar DELETE (DELETE api/user/{id})
            var deleteResponseUser = await _httpClient.DeleteAsync($"api/user/{createdUserId}");
            results.Add(
                CreateResult(
                    "User Delete",
                    deleteResponseUser.IsSuccessStatusCode
                        && deleteResponseUser.StatusCode == HttpStatusCode.NoContent,
                    deleteResponseUser.StatusCode
                )
            );

            // Testar READ BY ID (GET api/user/{id}) para confirmar DELETE
            var getByIdAfterDeleteResponseUser = await _httpClient.GetAsync(
                $"api/user/{createdUserId}"
            );
            results.Add(
                CreateResult(
                    "User ReadById (Delete Check)",
                    getByIdAfterDeleteResponseUser.StatusCode == HttpStatusCode.NotFound,
                    getByIdAfterDeleteResponseUser.StatusCode
                )
            );

            // Testar LOGOUT (POST api/auth/logout) - Assumindo que precisa de auth, mas testando endpoint
            var logoutResponse = await _httpClient.PostAsync("api/auth/logout", null);
            results.Add(
                CreateResult(
                    "Auth Logout",
                    logoutResponse.IsSuccessStatusCode,
                    logoutResponse.StatusCode
                )
            );

            // --- 4. TESTE DE AUTORIZAÇÃO PARA TaskController COM USUÁRIO DIFERENTE ---
            results.Add(
                new { Section = "--- TaskController Authorization Test with Different User ---" }
            );

            // Registrar e logar como segundo usuário
            var secondUserRegisterData = new AuthRequest
            {
                Name = "SecondTestUser",
                Email = "second_auth_test@example.com",
                Password = "SecondTestPassword123",
            };
            var secondRegisterResponse = await PostJsonAsync(
                "api/auth/register",
                secondUserRegisterData
            );
            results.Add(
                CreateResult(
                    "Second User Register",
                    secondRegisterResponse.IsSuccessStatusCode,
                    secondRegisterResponse.StatusCode
                )
            );

            var secondLoginData = new AuthRequest
            {
                Email = "second_auth_test@example.com",
                Password = "SecondTestPassword123",
            };
            var secondLoginResponse = await PostJsonAsync("api/auth/login", secondLoginData);
            var secondLoginResult = await DeserializeResponse<LoginResponse>(secondLoginResponse);
            results.Add(
                CreateResult(
                    "Second User Login",
                    secondLoginResponse.IsSuccessStatusCode,
                    secondLoginResponse.StatusCode,
                    secondLoginResult
                )
            );

            // Set auth header for second user (use safe extractor)
            var secondLoginToken = ExtractToken(secondLoginResult);
            if (!string.IsNullOrEmpty(secondLoginToken))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        "Bearer",
                        secondLoginToken
                    );
            }

            // Criar uma task para o segundo usuário (para verificar que ele pode acessar as suas próprias)
            var secondUserTaskData = new TodoItem
            {
                Title = "Task do Segundo Usuário",
                Description = "Descrição",
                IsCompleted = false,
                DueDate = DateTime.Now.AddDays(5),
            };
            var createSecondTaskResponse = await PostJsonAsync("api/task", secondUserTaskData);
            var createdSecondTask = await DeserializeResponse<TodoItem>(createSecondTaskResponse);
            int secondTaskId = createdSecondTask?.Id ?? -1;
            results.Add(
                CreateResult(
                    "Second User Task Create",
                    createSecondTaskResponse.IsSuccessStatusCode && secondTaskId > 0,
                    createSecondTaskResponse.StatusCode,
                    createdSecondTask
                )
            );

            // Tentar acessar READ ALL (GET api/task) - deve retornar apenas as tasks do segundo usuário
            var getAllAsSecondUserResponse = await _httpClient.GetAsync("api/task");
            var allTasksAsSecondUser = await DeserializeResponse<List<TodoItem>>(
                getAllAsSecondUserResponse
            );
            results.Add(
                CreateResult(
                    "Task ReadAll as Second User",
                    getAllAsSecondUserResponse.IsSuccessStatusCode
                        && (allTasksAsSecondUser?.Count == 1)
                        && allTasksAsSecondUser[0].Id == secondTaskId,
                    getAllAsSecondUserResponse.StatusCode,
                    new { Count = allTasksAsSecondUser?.Count }
                )
            );

            // Tentar acessar READ BY ID (GET api/task/{id}) da task do primeiro usuário - deve retornar NotFound
            var getTaskOfFirstUserResponse = await _httpClient.GetAsync(
                $"api/task/{createdTaskId}"
            );
            results.Add(
                CreateResult(
                    "Task ReadById of First User as Second User",
                    getTaskOfFirstUserResponse.StatusCode == HttpStatusCode.NotFound,
                    getTaskOfFirstUserResponse.StatusCode
                )
            );

            // Tentar UPDATE (PUT api/task/{id}) da task do primeiro usuário - deve retornar NotFound
            var updateTaskOfFirstUserResponse = await PutJsonAsync(
                $"api/task/{createdTaskId}",
                updatedTaskData
            );
            results.Add(
                CreateResult(
                    "Task Update of First User as Second User",
                    updateTaskOfFirstUserResponse.StatusCode == HttpStatusCode.NotFound,
                    updateTaskOfFirstUserResponse.StatusCode
                )
            );

            // Tentar DELETE (DELETE api/task/{id}) da task do primeiro usuário - deve retornar NotFound
            var deleteTaskOfFirstUserResponse = await _httpClient.DeleteAsync(
                $"api/task/{createdTaskId}"
            );
            results.Add(
                CreateResult(
                    "Task Delete of First User as Second User",
                    deleteTaskOfFirstUserResponse.StatusCode == HttpStatusCode.NotFound,
                    deleteTaskOfFirstUserResponse.StatusCode
                )
            );

            // Tentar GET COMPLETED (GET api/task/completed) - deve retornar apenas as tasks completas do segundo usuário (nenhuma, pois a criada não é completa)
            var getCompletedAsSecondUserResponse = await _httpClient.GetAsync("api/task/completed");
            var completedTasksAsSecondUser = await DeserializeResponse<List<TodoItem>>(
                getCompletedAsSecondUserResponse
            );
            results.Add(
                CreateResult(
                    "Task GetCompleted as Second User",
                    getCompletedAsSecondUserResponse.IsSuccessStatusCode
                        && (completedTasksAsSecondUser?.Count == 0),
                    getCompletedAsSecondUserResponse.StatusCode,
                    new { Count = completedTasksAsSecondUser?.Count }
                )
            );

            // --- 4. RESULTADO FINAL (Usando os tipos concretos) ---
            // Filtrar apenas os TestResult (que possuem a propriedade Passed)
            var finalResults = results.OfType<TestResult>().ToList();

            return Ok(
                new TestSummary
                {
                    Summary = "API Integration Tests Completed",
                    TotalTests = finalResults.Count,
                    Passed = finalResults.Count(r => r.Passed),
                    Failed = finalResults.Count(r => !r.Passed),
                    // Detalhes precisa ser List<object>, então usamos results, mas
                    // garantimos que Count está correto usando finalResults
                    Details = results,
                }
            );
        }

        // Mudar o retorno para o tipo concreto TestResult
        private TestResult CreateResult(
            string testName,
            bool passed,
            HttpStatusCode statusCode,
            object? data = null
        )
        {
            return new TestResult
            {
                TestName = testName,
                Passed = passed,
                StatusCode = (int)statusCode,
                Data = data,
            };
        }

        // --- Funções Auxiliares (mantidas) ---

        private async Task<HttpResponseMessage> PostJsonAsync<T>(string requestUri, T data)
        {
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return await _httpClient.PostAsync(requestUri, content);
        }

        private async Task<HttpResponseMessage> PutJsonAsync<T>(string requestUri, T data)
        {
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return await _httpClient.PutAsync(requestUri, content);
        }

        private async Task<T?> DeserializeResponse<T>(HttpResponseMessage response)
            where T : class
        {
            if (response.IsSuccessStatusCode)
            {
                try
                {
                    var content = await response.Content.ReadAsStringAsync();
                    return JsonSerializer.Deserialize<T>(
                            content,
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                        ) ?? null;
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }

        // Safely extract a token string from a deserialized response object.
        // Handles `System.Text.Json.JsonElement` (when Deserialize<object> was used)
        // and normal typed response objects (via reflection).
        private static string? ExtractToken(object? result)
        {
            if (result == null)
                return null;

            if (result is JsonElement je)
            {
                if (
                    je.ValueKind == JsonValueKind.Object
                    && je.TryGetProperty("Token", out var tokEl)
                )
                {
                    if (tokEl.ValueKind == JsonValueKind.String)
                        return tokEl.GetString();
                }
                return null;
            }

            // Try reflection to get a Token property
            try
            {
                var prop = result.GetType().GetProperty("Token");
                if (prop != null)
                {
                    var val = prop.GetValue(result);
                    return val?.ToString();
                }
            }
            catch
            {
                // ignore reflection errors, return null
            }

            return null;
        }
    }
}
