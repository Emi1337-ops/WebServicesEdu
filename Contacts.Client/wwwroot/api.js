export async function request(url, method = "GET", data, headers = {}) {
    const response = await fetch(url, {
        method,
        headers: data === undefined ? headers : { ...headers, "Content-Type": "application/json" },
        body: data === undefined ? undefined : JSON.stringify(data)
    });
    if (!response.ok) {
        const problem = await response.json().catch(() => null);
        const validation = problem?.errors && Object.values(problem.errors).flat().join(" ");
        throw new Error(validation || problem?.detail || problem?.title || `Ошибка запроса (${response.status}).`);
    }
    return response.status === 204 ? undefined : response.json();
}
