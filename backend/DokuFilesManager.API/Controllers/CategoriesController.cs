using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CategoriesController : ControllerBase
{
    private readonly ICategoriesService _categories;

    public CategoriesController(ICategoriesService categories)
    {
        _categories = categories;
    }

    [HttpGet("tree")]
    [Authorize(Policy = "categories.Read")]
    public async Task<IActionResult> GetTree(CancellationToken ct)
    {
        var tree = await _categories.GetTree(ct);
        return Ok(tree);
    }

    [HttpGet]
    [Authorize(Policy = "categories.Read")]
    public async Task<IActionResult> GetFlatList(CancellationToken ct)
    {
        var list = await _categories.GetFlatList(ct);
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "categories.Read")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var category = await _categories.GetById(id, ct);
        return Ok(category);
    }

    [HttpPost]
    [Authorize(Policy = "categories.Create")]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        var created = await _categories.Create(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.CategoryId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "categories.Update")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
    {
        var updated = await _categories.Update(id, request, ct);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "categories.Delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await _categories.Delete(id, ct);
        return Ok(result);
    }


    [HttpPost("sync")]
    [Authorize(Policy = "categories.sync.Update")]
    public async Task<IActionResult> SyncStorage(CancellationToken ct)
    {
        var report = await _categories.SyncStorage(ct);
        return Ok(report);
    }
}