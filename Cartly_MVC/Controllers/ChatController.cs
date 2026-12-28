using Cartly_MVC.Extensions;
using Cartly_MVC.Models;
using Cartly_MVC.Services;
using Cartly_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Cartly_MVC.Controllers;

// Appelé par wwwroot/js/chat.js. Les actions renvoient du JSON, pas une page HTML.
[Authorize(Roles = AppRoles.Customer)]
public class ChatController : Controller
{
    // Nom de la limite définie dans Program.cs.
    public const string RateLimitPolicy = "chat";

    private readonly ChatService _chatService;

    public ChatController(ChatService chatService)
    {
        _chatService = chatService;
    }

    [HttpGet]
    public async Task<IActionResult> History()
    {
        return Json(await _chatService.GetConversationsAsync(User.GetUserId()));
    }

    [HttpGet]
    public async Task<IActionResult> Messages(int id)
    {
        if (!await _chatService.ExistsAsync(id, User.GetUserId()))
        {
            return NotFound();
        }
        return Json(await _chatService.GetMessagesAsync(id, User.GetUserId()));
    }

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> Send(ChatQuestionViewModel model)
    {
        if (!ModelState.IsValid)
        {
            string error = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return BadRequest(new { error });
        }
        if (model.ConversationId.HasValue && !await _chatService.ExistsAsync(model.ConversationId.Value, User.GetUserId()))
        {
            return NotFound(new { error = "Cette conversation n'existe plus." });
        }

        ChatReplyViewModel? reply = await _chatService.SendAsync(
            User.GetUserId(), model.ConversationId, model.Message.Trim());
        if (reply == null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "L'assistant est indisponible pour le moment. Réessayez plus tard." });
        }
        return Json(reply);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await _chatService.DeleteAsync(id, User.GetUserId());
        return Json(new { deleted = true });
    }
}
