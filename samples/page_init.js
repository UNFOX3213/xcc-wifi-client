//IPå°åè½¬æ¢ææ´å
function ip2int(ip) {
			var num = 0;
			ip = ip.split(".");
			num = Number(ip[0]) * 256 * 256 * 256 + Number(ip[1]) * 256 * 256 + Number(ip[2]) * 256 + Number(ip[3]);
			num = num >>> 0;
			return num;
}
//æ´åè§£æä¸ºIPå°å
function _int2iP(num)
{
    var str;
    var tt = new Array();
    tt[0] = (num >>> 24) >>> 0;
    tt[1] = (((num << 8) >>> 24) >>> 0);
    tt[2] = (num << 16) >>> 24;
    tt[3] = (num << 24) >>> 24;
    str = String(tt[0]) + "." + String(tt[1]) + "." + String(tt[2]) + "." + String(tt[3]);
    return str;
}



/* ç­å¾æä»¶ï¼trueè¡¨ç¤ºå¼å§ï¼falseè¡¨ç¤ºç»æ */
function run_waitMe(obj, desc) {
	if (obj) {
		var effect = 'timer';
		$('body').waitMe({
			effect : effect,
			text : desc,
			bg : 'rgba(255,255,255,0.7)',
			color : '#000',
			sizeW : '60px',
			sizeH : '60px',
			source : ''
		});
	} else {
		$("body").waitMe("hide");
	}
}
function showNoticeInfo(obj){
	var  noticeInfo = $(obj).parent().find(".noticeInfo").html();
	var  title =$(obj).attr("title");
	 layer.open({
			type:1,
			title: title,
			btn:['å³é­'],
			closeBtn: 0,
			shade: 0.6,
			shadeClose: false, //chick shadeCloseå¦ç¹å»é®ç½©å³é­
			area: ['80%','80%'],
			content: noticeInfo
			,yes: function(index, layero){
				layer.closeAll();
		     }
		});
	//noticeInfo.layerModel({title:'ç³»ç»æ¶æ¯',center:true,bgColor:'rgba(0,0,0,.5)'});
}


function sbmitQustion(){

	 var answer = '', checkFlag = true, userId = $("#userId").val();
	 $("input[id^='exam_']").each(function(){// é¢ç®
		var quest = $(this).val();
		answer += quest+'_';
		var selnum = $("input[name='op_exam_"+quest+"']:checked").size();
		if(selnum>0){
			 $("input[name='op_exam_"+quest+"']:checked").each(function(){// éé¡¹
				answer += $(this).val()+ ';';
			});
			answer +='#';
		}else{// æ²¡æéæ©çé¢ç®
			$.tooltip('è¿ææªå®æçé¢ç®å¢!', tripFailTime, false);
			$("#exam_"+quest).focus();
			checkFlag = false;
		}
	 });

	if(checkFlag&&answer != ''){ //submit
		$.ajax({
			url : '/page/submitAnswer.do',
			data : {
				answer : answer,
				userId : userId
				},
			type : 'POST',
			dataType : 'json',
			success :function(rst){
				if(rst=='1'){
					$('#questShow').close();
					$.tooltip('é®å·æäº¤å®æ!', tripFailTime, false);
				}
			},error : function(rst){
				$.tooltip('é®å·æäº¤å¤±è´¥!', tripFailTime, false);
			//	alert('æäº¤é®å·å¤±è´¥');
			}
		});
	}
}

	// é®å·ä¿¡æ¯
function initQustoin(){
	var  hasQuest = true;
	if(questJSON==''){
		hasQuest =  false;
	}
	if(hasQuest){
				//è§£æé®å·json
		var content = '<div id="questShow">'; // start
		var onceFlag = true;
		for(var i = 0, k = questJSON.length; i <  k; i++){
			var quest = questJSON[i];
			if(window.console){console.log(quest.examContent)}
			if(onceFlag){
				content+='<div class="questtitle">'+quest.title+'<input  type="hidden" id="questId" value="'+quest.questId+'"/></div>';
				content += '<div class="questContent">';//content start
				onceFlag = false;
			}

			content +='<div><span class="quests"><p>'+quest.examNumber+'.'+ quest.examContent +': </p>'+'<input type="hidden" value="'+quest.examId+'" id="exam_'+quest.examId+'" /><input type="hidden" name="questNum" value="'+quest.examNumber+'"/></span><br>';
			var optionType = ''; // ç±»å
			if(quest.examType =='0'){ // åé
				optionType = 'type="radio"';
			}else{ //å¤é
				optionType = 'type="checkBox"';
			}
			var  options = quest.options;
			for(var m = 0,n = options.length; m<n;m++){ // éé¡¹
				var tmpOption = options[m];
				content +='<label><input '+optionType+' name="op_exam_'+quest.examId+'" value="'+tmpOption.optionId+'" />'+tmpOption.optionContent+'</label><br>'
				//content +=tmpOption.optionContent+' : '+tmpOption.optionId+' | ';
			}
			content +='</div><br>';
		}
		content += '<div class="questfoot"><input type="button" id="questBtn" onclick="sbmitQustion()" value="æäº¤é®å·"/></div><br>'
		content += '</div>';//content end
		content +='</div>'; //end
		$(content).layerModel({title:'é®å·',center:true,bgColor:'rgba(27, 5, 5, 0.87)'});

		//	$("#optiscrolldiv").optiscroll({ maxTrackSize: 20, preventParentScroll: true});
		//è°ç¨jså è½½æ ·å¼

	}

}


// æµ®å¨å¹¿åå¤ç
var x_float_notice = 50, y_float_notice = 60;
var xin = true, yin = true;
var step = 1;
var delay = 50;
var obj = document.getElementById("floatNotice");
function floatAD() {
	var L = T = 0;
	var R = $(window).width() - obj.offsetWidth;
	var B = $(window).height() - obj.offsetHeight;
	$("#floatNotice").css("top", (y_float_notice + document.body.scrollTop) + "px");
	$("#floatNotice").css("left", (x_float_notice + document.body.scrollLeft) + "px");
	x_float_notice = x_float_notice + step * (xin ? 1 : -1);
	if (x_float_notice < L) {
		xin = true;
		x_float_notice = L;
	}
	if (x_float_notice > R) {
		xin = false;
		x_float_notice = R;
	}
	y_float_notice = y_float_notice + step * (yin ? 1 : -1);
	if (y_float_notice < T) {
		yin = true;
		y_float_notice = T;
	}
	if (y_float_notice > B) {
		yin = false;
		y_float_notice = B;
	}
}

$(function() {
	function showTip(num,tip_obj){
		$(tip_obj).html('æ­£å¨ä¸ºæ¨æå¼é¡µé¢,è¯·ç¨ç­'+num+'ç§ï¼ç¹å»å¯å³é­ ');
	}
	var numTime = 0;	var  tip = $("#openWxFixed");var isWx = is_Wx();
	window.timingAllScreen = function(countTime, screenType) {

			tip.show();
		if ($("#authOpenWxClient").length > 0 && $("#authOpenWxClient").val() == 'true') {
			numTime = 5;
		} else {
			numTime = countTime;
		}
		if(window.console){
			console.log("å¨å±è§é¢å¹¿åç§æ°ï¼" + countTime);
		}

		if (parseInt(screenType) == 0) {

			var interval = setInterval(function() {

				--numTime;
				showTip(numTime, tip); // æ¾ç¤ºåè®¡æ¶
				if (numTime == 0) {
					clearTimeout(interval);
					$("#first_allscreen").remove();
					tip.hide(); //éèæç¤º
					if(window.console){
						console.log("æ¸é¤è®¤è¯åå¨å±å¹¿åï¼è§é¢ï¼");
					}

				}
			}, 1000);
		}
		if (parseInt(screenType) == 1) {
			var interval = setInterval(function() {
				--numTime;
					showTip(numTime, tip);
				if (numTime == 0) {
						clearTimeout(interval);
						$("#end_allscreen").remove();
						tip.hide(); //éèæç¤º
					if(window.console){
						console.log("æ¸é¤è®¤è¯åå¨å±å¹¿åï¼è§é¢ï¼");
					}

				}
			}, 1000);
		}
		if (parseInt(screenType) == 2) {
			var interval = setInterval(function() {
				--numTime;
				showTip(numTime, tip);
				if ($("#authOpenWxClient").length > 0 && $("#authOpenWxClient").val() == 'true') {
					if(window.console){
						console.log('è®¾ç½®äºèªå¨å¤èµ·å¾®ä¿¡åè½');
					}
					$("body").show();
					if (numTime == 3) {
						if(window.console){
							console.log("å¼å§ä¸´æ¶è®¤è¯:" + numTime);
						}
						if(!isWx){// å¾®ä¿¡æµè§å¨ä¸éæä½
							authPortalWx();
						}

					} else if (numTime == 1) {
						if(window.console){
							console.log("å¼å§å¤èµ·å¾®ä¿¡:" + numTime);
						}
						if(!isWx){// å¾®ä¿¡æµè§å¨ä¸éæä½
							openWxClient();
						}
					}

					if ($("#showTripInfo").length > 0) {
						if (numTime == 4) {
							$("#showTripInfo").text('è®¤è¯ä¸­.');
						} else if (numTime == 3) {
							$("#showTripInfo").text('è®¤è¯ä¸­..');
						} else if (numTime == 2) {
							$("#showTripInfo").text('è®¤è¯ä¸­...');
						} else if (numTime == 1) {
							$("#showTripInfo").text('è®¤è¯ä¸­....');
						}
					}
				}

				if (numTime == 0) {  //æ¸é¤ æ¸é¤è®¤è¯åå¨å±å¹¿åï¼å¾çï¼
					$("#openWxFixed").hide();
					clearTimeout(interval);
					if ($("#authOpenWxClient").length > 0 && $("#authOpenWxClient").val() == 'true') {
						// $("#openWxFixed").text("æ ¡åWIFIè®¤è¯é¡»å®è£å¾®ä¿¡ï¼å¦å·²å®è£è¯·å¿½ç¥æç¤ºï¼");
						$("#appTest").trigger('click');
						if(window.console){
							console.log('è®¾ç½®æç¤º');
						}
					} else {
						$("#notice_pic_first").remove();
							tip.hide(); //éèæç¤º
					}
					if(window.console){
						console.log("æ¸é¤è®¤è¯åå¨å±å¹¿åï¼å¾çï¼");
					}
				}
			}, 1000);
		}
		if (parseInt(screenType) == 3) {
			var interval = setInterval(function() {
				--numTime;
					showTip(numTime, tip);
				if (numTime == 0) {
					clearTimeout(interval);
					$("#notice_pic_end").remove();
						tip.hide(); //éèæç¤º
					if(window.console){
						console.log("æ¸é¤è®¤è¯åå¨å±å¹¿åï¼å¾çï¼");
					}
				}
			}, 1000);
		}
		if (parseInt(screenType) == 4) {
			var interval = setInterval(function() {
				--numTime;
						showTip(numTime, tip);
				if (numTime == 0) {
					clearTimeout(interval);

					var urlPam = $("#urlParameter").val();
					$("#goLoginForm").attr("action", "/webauth.do?" + urlPam).submit();

					$("#notice_pic_center").remove();
						tip.hide(); //éèæç¤º
					if(window.console){
						console.log("æ¸é¤è®¤è¯ä¸­å¨å±å¹¿åï¼å¾çï¼");
					}
				}
			}, 1000);
		}
		if (parseInt(screenType) == 5) {
			var interval = setInterval(function() {
				--numTime;
				showTip(numTime, tip);
				if (numTime == 0) {
					clearTimeout(interval);
					$("#center_allscreen").remove();
						tip.hide(); //éèæç¤º
					if(window.console){
						console.log("æ¸é¤è®¤è¯ä¸­å¨å±å¹¿åï¼è§é¢ï¼");
					}
				}
			}, 1000);
		}
	}

	// å¤æ­æ¯å¦å­å¨å¹¿å
	window.isHaslunbo1 = false;
	window.isHaslunbo2 = false;
	window.isHaslunbo3 = false;
	window.isHaslunbo4 = false;
	window.isHaslunbo5 = false;
	window.isHaslunbo6 = false;
	window.isHasQuan_front = false; // è®¤è¯åå¨å±ï¼å¾çï¼
	window.isHasQuan_center = false; // è®¤è¯ä¸­å¨å±ï¼å¾çï¼
	window.isHasQuan_end = false; // è®¤è¯åå¨å±ï¼å¾çï¼
	window.isHasQuan_front_v = false; // è®¤è¯åå¨å±ï¼è§é¢ï¼
	window.isHasQuan_center_v = false; // è®¤è¯ä¸­å¨å±ï¼è§é¢ï¼
	window.isHasQuan_end_v = false; // è®¤è¯åå¨å±ï¼è§é¢ï¼
	window.isHasFloatNotice = false; // æµ®å¨å¹¿å

	window.timeQuan_front = 10;
	window.timeQuan_center = 10;
	window.timeQuan_end = 10;
	window.questWatiTime = 0;
	/* å­å¨åå°å¹¿åçæåµä¸ï¼åå§åç³»ç»å¹¿åï¼ç»å½åï¼ */
	function initNotice_Option() {
		for (var i = 0, k=noticeJSON.length; i < k; i++) {
			var portalpageaddr = noticeJSON[i].portalpageaddr; //
			var liststyle = noticeJSON[i].liststyle; // å¹¿åç±»å
			var nurl = noticeJSON[i].nurl; // å¹¿åé¾æ¥
			var notice_img1 = noticeJSON[i].message; // å¹¿åå¾ç
			var notice_type = noticeJSON[i].type // å¹¿åç±»å
			var notice_pottype = noticeJSON[i].poptype // å¼¹åºå¹¿åæ¶é´æ®µ
			var notice_title = noticeJSON[i].title; // å¹¿åæ é¢
			var notice_id = noticeJSON[i].id; // å¹¿åId
			var notice_listtime = noticeJSON[i].listtime; // å¹¿åæ¶é¿
			if (nurl == 'null' || nurl == '' || nurl == 'undefined') {
				nurl = "";
			} else {
				nurl = 'href="' + nurl + '"';
			}
			if (liststyle == "3" && notice_type == '2') {
				// è½®æ­å¹¿å
				if (portalpageaddr == "1") {
					$("#notice_pic1").append("<li time="+ notice_listtime + "><a onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					isHaslunbo1 = true;
					if(window.console){
						console.log("å­å¨è½®æ­å¹¿å1");
						$("#logoDiv").show();
					}
					$("#notice_logo").attr("src",notice_img1);
				}
				if (portalpageaddr == "2") {
					$("#notice_pic2").append("<li time="+ notice_listtime + "><a onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					isHaslunbo2 = true;
					if(window.console){
						console.log("å­å¨è½®æ­å¹¿å2");
					}
				}
				if (portalpageaddr == "3") {
					$("#notice_pic3").append("<li><a onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					isHaslunbo3 = true;
					if(window.console){
						console.log("å­å¨è½®æ­å¹¿å3");
					}
				}
				if (portalpageaddr == "4") {
					$("#notice_pic4").append("<li><a onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					isHaslunbo4 = true;
					if(window.console){
						console.log("å­å¨è½®æ­å¹¿å4");
					}
				}
				if (portalpageaddr == "5") {
					$("#notice_pic5").append("<li><a onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					isHaslunbo5 = true;
					if(window.console){
						console.log("å­å¨è½®æ­å¹¿å5");
					}
				}
				if (portalpageaddr == "6") {
					$("#notice_pic6").append("<li><a onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					isHaslunbo6 = true;
					if(window.console){
						console.log("å­å¨è½®æ­å¹¿å6");
					}

				}
			} else if (liststyle == "0") {
				// æå­å¹¿å
				var notices = '';
				if(nurl!=''){// å·²å®ä¹url
					notices = "<a " + nurl + " target=" + '"_blank"' + " style='float:left;'>"+notice_title+"</a>";
				}else{
					notices = "<a  onclick='showNoticeInfo(this)'  target='_blank' title="+notice_title+">" + notice_title+"</a><div class='noticeInfo'><br><pre style='padding-left:5px;'>"+notice_img1+"</pre><br><br></div>";
				}

				if (portalpageaddr == '1') {
					$("#notice_message1").empty();
					$("#notice_message1").append(notices);
					if(window.console){
						console.log("å­å¨æå­å¹¿å1");
					}
				} else if (portalpageaddr == '2') {
					$("#notice_message2").empty();
					$("#notice_message2").append(notices);
					if(window.console){
						console.log("å­å¨æå­å¹¿å2");
					}
				} else if (portalpageaddr == '3') {
					$("#notice_message3").empty();
					$("#notice_message3").append(notices);
					if(window.console){
						console.log("å­å¨æå­å¹¿å3");
					}
				} else if (portalpageaddr == '4') {
					$("#notice_message4").empty();
					$("#notice_message4").append(notices);
					if(window.console){
						console.log("å­å¨æå­å¹¿å4");
					}
				} else if (portalpageaddr == '5') {
					$("#notice_message5").empty();
					$("#notice_message5").append(notices);
					if(window.console){
						console.log("å­å¨æå­å¹¿å5");
					}
				} else if (portalpageaddr == '6') {
					$("#notice_message6").empty();
					$("#notice_message6").append(notices);
					if(window.console){
						console.log("å­å¨æå­å¹¿å6");
					}
				}
			} else if (liststyle == "2" && notice_type == '2' && notice_pottype == '0' && $("#act").val() != 'LOGINSUCC') {
				// è®¤è¯åï¼å¨å±å¹¿åï¼å¾ç
				$("#notice_pic_first").show();
				$("#notice_pic_first").css("position", "fixed");
				$("#notice_pic_first").css("top", "0px");
				$("#notice_pic_first").css("left", "0px");
				$("#notice_first").append("<li><a onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
				isHasQuan_front = true;
				timeQuan_front = notice_listtime;
				window.questWatiTime = notice_listtime*1000;
				if(window.console){
					console.log("å­å¨è®¤è¯åå¨å±å¹¿åï¼å¾çï¼");
				}
			} else if (liststyle == "2" && notice_type == '2' && notice_pottype == '2' && $("#act").val() != 'LOGINSUCC') {
				// è®¤è¯ä¸­ï¼å¨å±å¹¿åï¼å¾ç
				$("#notice_pic_center").css("position", "fixed");
				$("#notice_pic_center").css("top", "0px");
				$("#notice_pic_center").css("left", "0px");
				$("#notice_center").append("<li style='width:100%;height:100%;'><a style='width:100%;height:100%;' onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img style='width:100%;height:100%;' src=" + '"' + notice_img1 + '"' + "/></a></li>");
				isHasQuan_center = true;
				timeQuan_center = notice_listtime;
				if(window.console){
					console.log("å­å¨è®¤è¯ä¸­å¨å±å¹¿åï¼å¾çï¼");
				}
			} else if (liststyle == "2" && notice_type == '3' && notice_pottype == '0' && $("#act").val() != 'LOGINSUCC') {
				// è®¤è¯åï¼å¨å±å¹¿åï¼è§é¢
				$("#first_allscreen").show();
				$("#first_allscreen").css("position", "fixed");
				$("#first_allscreen,#first_allscreen_desc").css("width", clientWidth);
				$("#first_allscreen,#first_allscreen_desc").css("height", clientHeight);
				$("#first_allscreen").css("top", "0px");
				$("#first_allscreen").css("left", "0px");
				$("#first_allscreen_desc").append('<li style="width:' + clientWidth + 'px;height:' + clientHeight + 'px"><video muted width="' + clientWidth + 'px" height="' + clientHeight + 'px" id="videoPlay" autoplay="autoplay" loop="loop"><source id="videoPlay1" src="' + notice_img1.split(",")[0] + '" type="video/ogg"><source id="videoPlay2" src="' + notice_img1.split(",")[1] + '" type="video/mp4"></video></li>');
				isHasQuan_front_v = true;
				timeQuan_front = notice_listtime;
				window.questWatiTime = notice_listtime*1000;
				// ç¹å»ç§»é¤å±æ§æ­æ¾å£°é³ï¼è¾¾å°èªå¨æ­æ¾ææ
				document.body.addEventListener('mousedown', function(){
					var vdo = $('#videoPlay')[0]; //jquery
					if (vdo) vdo.muted = false;
				}, false);
				if(window.console){
					console.log("å­å¨è®¤è¯åå¨å±å¹¿åï¼è§é¢ï¼");
				}
			} else if (liststyle == "2" && notice_type == '3' && notice_pottype == '2' && $("#act").val() != 'LOGINSUCC') {
				// è®¤è¯ä¸­ï¼å¨å±å¹¿åï¼è§é¢
				$("#center_allscreen").css("position", "fixed");
				$("#center_allscreen,#center_allscreen_desc").css("width", clientWidth);
				$("#center_allscreen,#center_allscreen_desc").css("height", clientHeight);
				$("#center_allscreen").css("top", "0px");
				$("#center_allscreen").css("left", "0px");
				$("#center_allscreen_desc").append('<li style="width:' + clientWidth + 'px;height:' + clientHeight + 'px"><video muted width="' + clientWidth + 'px" height="' + clientHeight + 'px" id="videoPlay" autoplay="autoplay" loop="loop"><source id="videoPlay1" src="' + notice_img1 + '" type="video/ogg"><source id="videoPlay2" src="' + notice_img1 + '" type="video/mp4"></video></li>');
				isHasQuan_center_v = true;
				timeQuan_center = notice_listtime;
				// ç¹å»ç§»é¤å±æ§æ­æ¾å£°é³ï¼è¾¾å°èªå¨æ­æ¾ææ
				document.body.addEventListener('mousedown', function(){
					var vdo = $('#videoPlay')[0]; //jquery
					if (vdo) vdo.muted = false;
				}, false);
				if(window.console){
					console.log("å­å¨è®¤è¯ä¸­å¨å±å¹¿åï¼è§é¢ï¼");
					}
			} else if (liststyle == "2" && notice_type == '2' && notice_pottype == '1' && $("#auth_success").length > 0) {
				// è®¤è¯åï¼å¨å±å¹¿åï¼å¾ç
				$("#notice_pic_end").show();
				$("#notice_pic_end").css("position", "fixed");
				$("#notice_pic_end").css("top", "0px");
				$("#notice_pic_end").css("left", "0px");
				$("#notice_pic_end").append("<li><a onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
				isHasQuan_end = true;
				timeQuan_end = notice_listtime;
				if(window.console){
					console.log("å­å¨è®¤è¯åå¨å±å¹¿åï¼å¾çï¼");
					}
			} else if (liststyle == "2" && notice_type == '3' && notice_pottype == '1' && $("#auth_success").length > 0) {
				// è®¤è¯åï¼å¨å±å¹¿åï¼è§é¢
				$("#end_allscreen").show();
				$("#end_allscreen").css("position", "fixed");
				$("#end_allscreen,#end_allscreen_desc").css("width", clientWidth);
				$("#end_allscreen,#end_allscreen_desc").css("height", clientHeight);
				$("#end_allscreen").css("top", "0px");
				$("#end_allscreen").css("left", "0px");
				$("#end_allscreen").append('<li style="width:' + clientWidth + 'px;height:' + clientHeight + 'px"><video muted width="' + clientWidth + 'px" height="' + clientHeight + 'px" id="videoPlay" autoplay="autoplay" loop="loop"><source id="videoPlay1" src="' + notice_img1 + '" type="video/ogg"><source id="videoPlay2" src="' + notice_img1 + '" type="video/mp4"></video></li>');
				isHasQuan_end_v = true;
				timeQuan_end = notice_listtime;
				// ç¹å»ç§»é¤å±æ§æ­æ¾å£°é³ï¼è¾¾å°èªå¨æ­æ¾ææ
				document.body.addEventListener('mousedown', function(){
					var vdo = $('#videoPlay')[0]; //jquery
					if (vdo) vdo.muted = false;
				}, false);
				if(window.console){
					console.log("å­å¨è®¤è¯åå¨å±å¹¿åï¼è§é¢ï¼");
					}
			} else if (liststyle == "4" && notice_type == '2') {
				// å¹³å°ææ¾
				if (portalpageaddr == "1") {
					$("#notice_pic1").append("<li><a " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					if(window.console){
						console.log("å­å¨å¹³å°å¹¿å1");
						$("#logoDiv").show();
					}
				}
				if (portalpageaddr == "2") {
					$("#notice_pic2").append("<li><a " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					if(window.console){
						console.log("å­å¨å¹³å°å¹¿å2");
					}
				}
				if (portalpageaddr == "3") {
					$("#notice_pic3").append("<li><a " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					if(window.console){
						console.log("å­å¨å¹³å°å¹¿å3");
					}
				}
				if (portalpageaddr == "4") {
					$("#notice_pic4").append("<li><a " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					if(window.console){
						console.log("å­å¨å¹³å°å¹¿å4");
					}
				}
				if (portalpageaddr == "5") {
					$("#notice_pic5").append("<li><a " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					if(window.console){
					console.log("å­å¨å¹³å°å¹¿å5");
					}
				}
				if (portalpageaddr == "6") {
					$("#notice_pic6").append("<li><a " + nurl + " target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					if(window.console){
					console.log("å­å¨å¹³å°å¹¿å6");
					}
				}
			} else if (liststyle == "7") {
				if (!isHasFloatNotice) {
					$("#floatNotice").show();
					//$("#floatNotice").append('<a style="width:100%;height:100%;" ' + nurl + ' target="_blank"><img style="width:100%;height:100%;" src="' + notice_img1 + '"/></a>');

					$("#floatNotice").append("<a style=âwidth:100%;height:100%;â  onclick=" + '"sendNoticeInfo(this,' + "'" + notice_id + "','" + notice_title + "','" + liststyle + "','" + notice_pottype + "'" + ')"' + " id=" + '"' + notice_id + "_" + notice_title + '"' + " " + nurl + " target=" + '"_blank"' + "><img style='width:100%;height:100%;' src=" + '"' + notice_img1 + '"' + "/></a>");




					isHasFloatNotice = true;
					var itl = setInterval('floatAD()', delay);
					if(window.console){
						console.log("å­å¨æµ®å¨å¹¿å");
					}
				}
			}
		}
		if (isHasQuan_front) {
			new timingAllScreen(timeQuan_front, 2);
		}
		if (isHasQuan_center) {
		}
		if (isHasQuan_end && $("#auth_success").length > 0) {
			new timingAllScreen(timeQuan_end, 3);
		}
		if (isHasQuan_front_v) {
			new timingAllScreen(timeQuan_front, 0);
		}
		if (isHasQuan_center_v) {
		}
		if (isHasQuan_end_v && $("#auth_success").length > 0) {
			new timingAllScreen(timeQuan_end, 1);
		}
	}

	/* å¦ææ²¡æå¹¿ååå®¹å è½½ï¼åå°è¯å è½½è®¾ç½®å¥½çååµå¹¿åï¼ä¸æ¯æè®¾ç½®ç¹å»å¾çè¶é¾æ¥ï¼ */
	function initNotice_Default() {
		if (!isHaslunbo1) {
			var notice1_childs = $("#notice_pic1").children();
			 $("#notice_pic1_box").height(0);
			if (notice1_childs.length <= 0) {
				$("input[name='notice_pic_loop1']").each(function() {
					var notice_img1 = $(this).val();
					$("#notice_pic1").append("<li><a target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
					$("#notice_logo").attr("src",notice_img1);
				});
			}
			if (notice1_childs.length > 0) {
				if(window.console){
					console.log("å è½½é»è®¤è½®æ­å¹¿å1:" + notice1_childs.length);
					}
			}
		}

		if (!isHaslunbo2) {
			var notice2_childs = $("#notice_pic2").children();
			$("#notice_pic2_box").height(0); //éèå¹¿å
			if (notice2_childs.length <= 0) {
				$("input[name='notice_pic_loop2']").each(function() {
					var notice_img1 = $(this).val();
					var dom_obj = "<li><a target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>";
					$("#notice_pic2").append(dom_obj);
				});
			}
			if (notice2_childs.length > 0) {
				if(window.console){
					console.log("å è½½é»è®¤è½®æ­å¹¿å2:" + notice2_childs.length);
					}
			}
		}
		if (!isHaslunbo3) {
			var notice3_childs = $("#notice_pic3").children();
			if (notice3_childs.length <= 0) {
				$("input[name='notice_pic_loop3']").each(function() {
					var notice_img1 = $(this).val();
					$("#notice_pic3").append("<li><a target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
				});
			}

			if (notice3_childs.length > 0) {
				if(window.console){
					console.log("å è½½é»è®¤è½®æ­å¹¿å3:" + notice3_childs.length);
					}
			}
		}

		if (!isHaslunbo4) {
			var notice4_childs = $("#notice_pic4").children();
			if (notice4_childs.length <= 0) {
				$("input[name='notice_pic_loop4']").each(function() {
					var notice_img1 = $(this).val();
					$("#notice_pic4").append("<li><a target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
				});
			}

			if (notice4_childs.length > 0) {
				if(window.console){
					console.log("å è½½é»è®¤è½®æ­å¹¿å4:" + notice4_childs.length);
					}
			}
		}

		if (!isHaslunbo5) {
			var notice5_childs = $("#notice_pic5").children();
			if (notice5_childs.length <= 0) {
				$("input[name='notice_pic_loop5']").each(function() {
					var notice_img1 = $(this).val();
					$("#notice_pic5").append("<li><a target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
				})
			}

			if (notice5_childs.length > 0) {
				if(window.console){
					console.log("å è½½é»è®¤è½®æ­å¹¿å5:" + notice5_childs.length);
					}
			}
		}

		if (!isHaslunbo6) {
			var notice6_childs = $("#notice_pic6").children();
			if (notice6_childs.length <= 0) {
				$("input[name='notice_pic_loop6']").each(function() {
					var notice_img1 = $(this).val();
					$("#notice_pic6").append("<li><a target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
				});
			}

			if (notice6_childs.length > 0) {
				if(window.console){
					console.log("å è½½é»è®¤è½®æ­å¹¿å6:" + notice6_childs.length);
					}
			}
		}

		if (!isHasQuan_front && !isHasQuan_front_v && $("#auth_success").length == 0) {
			var notice_first = $("#notice_first").children();
			if (notice_first.length <= 0) {
				$("input[name='notice_pic_screendefault1']").each(function() {
					var notice_img1 = $(this).val();
					$("#notice_first").append("<li><a target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
				});
			}
			if ($("#notice_first").children().length > 0) {
				if(window.console){
				console.log("å è½½é»è®¤è®¤è¯åå¨å±å¹¿åï¼å¾çï¼:" + $("#notice_first").children().length);
					}
				$("#notice_pic_first").show();
				$("#notice_pic_first").css("position", "fixed");
				$("#notice_pic_first").css("top", "0px");
				$("#notice_pic_first").css("left", "0px");
				new timingAllScreen(10, 2);
			}
		}

		if (!isHasQuan_end && !isHasQuan_end_v && $("#auth_success").length > 0) {
			var notice_end = $("#notice_end").children();
			if (notice_end.length <= 0) {
				$("input[name='notice_pic_screendefault3']").each(function() {
					var notice_img1 = $(this).val();
					$("#notice_end").append("<li><a target=" + '"_blank"' + "><img src=" + '"' + notice_img1 + '"' + "/></a></li>");
				});
			}
			if ($("#notice_end").children().length > 0) {
				if(window.console){
					console.log("å è½½é»è®¤è®¤è¯åå¨å±å¹¿åï¼å¾çï¼:" + $("#notice_end").children().length);
					}

				$("#notice_pic_end").show();
				$("#notice_pic_end").css("position", "fixed");
				$("#notice_pic_end").css("top", "0px");
				$("#notice_pic_end").css("left", "0px");
				new timingAllScreen(5, 3);
			}
		}

		if (!isHasFloatNotice) {
			var floatNum = 0;
			$("input[name='notice_pic_float']").each(function() {
				if (floatNum == 0) {
					var notice_img1 = $(this).val();
					$("#floatNotice").append('<img style="width:100%;height:100%;" src="' + notice_img1 + '"/>');
					if(window.console){
						console.log("å è½½é»è®¤æµ®å¨å¹¿å");
					}
					var itl = setInterval('floatAD()', delay);
				}
				++floatNum;
			});
		}
	}

	function initNotice() {
		initNotice_Option(); // å è½½èªå®ä¹å¹¿å
		initNotice_Default(); // å è½½é»è®¤å¹¿å
	}

	/* åå§åé¡µé¢è®¾ç½®ï¼åæ°ï¼å±æ§ï¼ */
	function initPara() {
		initNotice(); // åå§åé¡µé¢å¹¿å
		setTimeout("initQustoin()",window.questWatiTime);// åå§åé®å·
		$("#goLoginForm").attr("action", "/webauth.do");
		$("#goLoginForm").attr("method", "post");
	}
	initPara();
});

/* è®¾ç½®å è½½è½®æ­å¹¿å */
jQuery(function($) {
	if ($("#notice_pic1").children().length > 0) {
		var notice_box1_width = $("#notice_pic1_box").parent().width();
		var notice_box1_height = $("#notice_pic1_box").parent().height();
		$('#notice_pic1_box').slideBox({
			hideBottomBar : true,
			width : notice_box1_width,
			height : notice_box1_height
		});
		if ($("#notice_pic1").children().length <= 0) {
			$('#notice_pic1_box').width(notice_box1_width);
			$('#notice_pic1_box').height(notice_box1_height);
		}
	}

	if ($("#notice_pic2").children().length > 0) {
		var notice_box2_width = $("#notice_pic2_box").parent().width();
		var notice_box2_height = $("#notice_pic2_box").parent().height();
		$('#notice_pic2_box').slideBox({
			hideBottomBar : true,
			width : notice_box2_width,
			height : notice_box2_height
		});
		if ($("#notice_pic2").children().length <= 0) {
			$('#notice_pic2_box').width(notice_box2_width);
			$('#notice_pic2_box').height(notice_box2_height);
		}
	}

	if ($("#notice_pic3").children().length > 0) {
		var notice_box3_width = $("#notice_pic3_box").parent().width();
		var notice_box3_height = $("#notice_pic3_box").parent().height();
		$('#notice_pic3_box').slideBox({
			hideBottomBar : true,
			width : notice_box3_width,
			height : notice_box3_height
		});
		if ($("#notice_pic3").children().length <= 0) {
			$('#notice_pic3_box').width(notice_box3_width);
			$('#notice_pic3_box').height(notice_box3_height);
		}
	}

	if ($("#notice_pic4").children().length > 0) {
		var notice_box4_width = $("#notice_pic4_box").parent().width();
		var notice_box4_height = $("#notice_pic4_box").parent().height();
		$('#notice_pic4_box').slideBox({
			hideBottomBar : true,
			width : notice_box4_width,
			height : notice_box4_height
		});
		if ($("#notice_pic4").children().length <= 0) {
			$('#notice_pic4_box').width(notice_box4_width);
			$('#notice_pic4_box').height(notice_box4_height);
		}
	}

	if ($("#notice_pic5").children().length > 0) {
		var notice_box5_width = $("#notice_pic5_box").parent().width();
		var notice_box5_height = $("#notice_pic5_box").parent().height();
		$('#notice_pic5_box').slideBox({
			hideBottomBar : true,
			width : notice_box5_width,
			height : notice_box5_height
		});
		if ($("#notice_pic5").children().length <= 0) {
			$('#notice_pic5_box').width(notice_box5_width);
			$('#notice_pic5_box').height(notice_box5_height);
		}
	}

	if ($("#notice_pic6").children().length > 0) {
		var notice_box6_width = $("#notice_pic6_box").parent().width();
		var notice_box6_height = $("#notice_pic6_box").parent().height();
		$('#notice_pic6_box').slideBox({
			hideBottomBar : true,
			width : notice_box6_width,
			height : notice_box6_height
		});
		if ($("#notice_pic6").children().length <= 0) {
			$('#notice_pic6_box').width(notice_box6_width);
			$('#notice_pic6_box').height(notice_box6_height);
		}
	}

	if ($("#notice_first").children().length > 0) {
		var notice_first_width = clientWidth;
		var notice_first_height = clientHeight;
		$('#notice_pic_first').slideBox({
			hideBottomBar : true,
			width : notice_first_width,
			height : notice_first_height
		});
		if ($("#notice_first").children().length <= 0) {
			$('#notice_pic_first').width(notice_first_width);
			$('#notice_pic_first').height(notice_first_height);
		}
	}

	if ($("#notice_end").children().length > 0) {
		var notice_end_width = clientWidth;
		var notice_end_height = clientHeight;
		$('#notice_pic_end').slideBox({
			hideBottomBar : true,
			width : notice_end_width,
			height : notice_end_height
		});
		if ($("#notice_end").children().length <= 0) {
			$('#notice_pic_end').width(notice_first_width);
			$('#notice_pic_end').height(notice_first_height);
		}
	}
});

/* åå§ååç´ è®¾ç½®ï¼å¬æï¼ */
$(function() {
	$("#userId").show();
	$("#userId").focus();

	// è·åå¯ç åç´ çæ§å¶
	if ($("#listgetpass").val() == '0') {
		$("#getpasswd").hide();
		$("#getpasswd_Con").hide();
	} else {
		$("#getpasswd").show();
		$("#getpasswd_Con").show();
	}

	// QQç»å½åå§å
	var urlParameter = $("#urlParameter").val();
	if ($("#listqqauth").val() == '1') {
		$("#qqSwitch").show();
	} else {
		$("#qqSwitch").hide();
	}
	// å¾®ååå§å
	if ($("#listwbauth").val() == '1') {
		$("#wbSwitch").show();
	} else {
		$("#wbSwitch").hide();
	}

	/* åå¼æé® */
	if($("#onlinepayvalue").val() == '1'){
		$("#recharge").show();
	}else{
		$("#recharge").hide();
	}

	function showWxSwitch_Block() {
		$(".wxSwitch_block").each(function() {
			$(this).css("display", "block");
		});
	}

	// å¾®ä¿¡åå§å
	if ($("#listwxauth").val() == '1') {
		$("#wxSwitch").show();
		showWxSwitch_Block()
	} else if ($("#listwxsysauth").val() == '1') {
		$("#wxSwitch").show();
		showWxSwitch_Block();
	} else if ($("#listwxwifiauth").val() == '1') {
		$("#wxSwitch").show();
		showWxSwitch_Block();
	} else {
		$("#wxSwitch").hide();
	}
	// è·åå¯ç æé®åå§å
	if ($("#listgetpass").val() == '0') {
		$("#getpasswd").hide();
	} else {
		$("#getpasswd").show();
	}
	// ä¸é®ä¸ç½
	if ($("#auth_type").val() == '1') {
		$("#quickAuth").show();
	} else if ($("#auth_type").val() == '0') {
		$("#quickAuth").hide();
	}
	/*æ æç¥*/
	if($("#recordmac").val() == '0'){
		$("#maca").hide();
	}else{
		$("#maca").show();
	}
	// æ æç¥ç¹å»è®¤è¯
	if ($("#listbindmac").val() == '2') {
		if ($("#userId").length == 0) {
			$("#goLoginForm").append('<input id="userId" type="hidden" name="userId" value="' + $("#userid2").val() + '"/>');
		} else {
			$("#userId").val($("#userid2").val());
		}
		if ($("#passwd").length == 0) {
			$("#goLoginForm").append('<input id="passwd" type="hidden" name="passwd" value="' + $("#passwd2").val() + '"/>');
		} else {
			$("#passwd").val($("#passwd2").val());
		}
	}

	$("#userLogin").hide();
});

/* ç§æåå§åå½æ° */
var init_private = function() {
	if ($("#listwbauth").val() == '0' && $("#listwxauth").val() == '0' && $("#listqqauth").val() == '0') {
		$("#thirdLogin").hide();
	}
}
init_private();

/* è®°å½ç¹å»å¹¿åå½æ° */
function sendNoticeInfo(obj, id, title, liststyle, poptype) {
	if(window.console){
		console.log("ç¹å»å¹¿åï¼ä¿å­è®°å½");
					}
	var areaId = $("#areaId").val();
	var templatetype = $("#terminalType").val();
	$.ajax({
		url : "/writeNoticeOperation.do",
		type : "POST",
		contentType : "application/x-www-form-urlencoded; charset=utf-8",
		data : {
			id : id,
			title : title,
			liststyle : liststyle,
			poptype : poptype,
			areaId : areaId,
			templatetype : templatetype
		}
	});
}

function dealGetPassSMS() {
	var count = 15;
	var getpasswdDesc = $("#getpasswd").text();
	$("#getpasswd").attr("disabled", true);
	var terval = setInterval(function() {
		--count;
		var d = new Date();
		if (count == 0) {
			$("#getpasswd").text(getpasswdDesc);
			$("#getpasswd").attr("disabled", false);
			clearTimeout(terval);
			return false;
		}
		$("#getpasswd").text(count + "S");
	}, 1000);
};

/* è·åç­ä¿¡ç»å½æ¶æ¯ */
$("#getAuthMessUrl").bind("click", function() {
	if ($("#getAuthMessUrl").attr("disabled") == 'disabled') {
		return false;
	}
	$("#getAuthMessUrl").attr("disabled", "disabled");
	var userId = $("#userId").val();
	var groupId = $("#groupId").val();
	var pageid = $("#pageid").val();
	var areaId = $("#areaId").val();
	var wlanacip = $("#wlanacip").val();
	var wlanacname = $("#wlanacname").val();
	var vlanid = $("#vlanid").val();
	var mac = $("#mac").val();
	var ssid = $("#ssid").val();
	var wlanuserip = $("#wlanuserip").val();
    var operatorastrict = $("#operatorastrict").val();
	if ($("#userId").val() != "") {
		var userId = document.getElementById("userId").value;
//		var checkphone = /^(?:13\d|15\d|17\d|19\d|18[0123456789]|19[0123456789])-?\d{5}(\d{3}|\*{3})$/;
//		if (!checkphone.test(userId)) {
//			$.tooltip('è¯·è¾å¥æ­£ç¡®çææºå·', tripFailTime, false);
//			$("#getAuthMessUrl").removeAttr("disabled");
//			return false;
//		}

		if (userId.length != 11) {
			$.tooltip('è¯·è¾å¥æ­£ç¡®çææºå·', tripFailTime, false);
			$("#getAuthMessUrl").removeAttr("disabled");
			return false;
		}

		// è·åæ¨¡çID
		var id = $("#pageid").val();
		// æªåurlè·å¾æéåæ°
		var URLParams = new Array();
		var aParams = document.location.search.substr(1).split('&');
		for (i = 0; i < aParams.length; i++) {
			var aParam = aParams[i].split('=');
			URLParams[aParam[0]] = aParam[1];
		}
		// å¤æ­åæ°ä¸ä¼ å
		var wlanacname = URLParams["wlanacname"];
		if (wlanacname == null) {
			var wlanacname = "";
		}
		var wlanuserip = URLParams["wlanuserip"];
		if (wlanuserip == null) {
			var wlanuserip = "";
		}
		var wlanacip = URLParams["wlanacip"]
		if (wlanacip == null) {
			var wlanacip = "";
		}
		var vlanid = URLParams["vlanid"];
		if (vlanid == null) {
			var vlanid = "";
		}
		var ssid = URLParams["ssid"];
		if (ssid == null) {
			var ssid = "";
		}
		$.ajax({
			url : "/urlAuth.do",
			type : "POST",
			data : {
				userId : userId,
				id : id,
				wlanacname : wlanacname,
				vlanid : vlanid,
				ssid : ssid,
				wlanacip : wlanacip,
				mac : mac,
				wlanuserip : wlanuserip
			},
			dataType : "json",
			success : function(json) {
				switch (json.check) {
					case 0:
						$.tooltip('å¯¹ä¸èµ·ï¼æ­¤æ¬¡è·åç­ä¿¡éªè¯æ¶æ¯å¤±è´¥ï¼è¯·ç¨ååè¯ï¼', tripFailTime, false);
						$("#getAuthMessUrl").removeAttr("disabled");
						break;
					case 1:
						break;
					case 6:
						$.tooltip('å½åè´¦æ·å·²è¢«éå¶ï¼è¯·èç³»ç³»ç»ç®¡çåï¼', tripFailTime, false);
						break;
				}
			},
			error : function(msg) {
				$.tooltip('åéç­ä¿¡éè¯¯ï¼è¯·ç¨ååè¯!', tripFailTime, false);
				$("#getAuthMessUrl").removeAttr("disabled");
			}
		});
	} else {
		$.tooltip('è¯·åå¡«åææºå·', tripFailTime, false);
		$("#getAuthMessUrl").removeAttr("disabled");
		return false;
	}
});

/* limt_operator */
function checkLimt(mobile, allowType){
	if(allowType == ''|| typeof(allowType) == "undefined" || allowType.length == 0){
		$.tooltip('æ¨çææºå·ç ä¸åè®¸ä½¿ç¨', tripFailTime, false);
			$("#getAuthMessUrl").removeAttr("disabled");
		return false;
	}
//	var  isChinaMobile = /^134[0-8]\\d{7}$|^(?:13[5-9]|147|15[01-27-89]|178|18[23-478])\d{8}$/; //ç§»å¨
	var  isChinaMobile = /^134[0-9]\\d{7}$|^(?:13[5-9]|147|15[0-9]|178|18[0-9]|19[0-9])\d{8}$/; //ç§»å¨
	var isChinaUnion = /^(?:13[0-2]|145|15[56]|176|18[56])\d{8}$/; //åèé
	var isChinaTelcom = /^(?:133|153|177|19[0-9]|18[0-9])\d{8}$/; // çµä¿¡æ¹é¢æ²¡ç»åºç­å¤
	var isOtherTelphone = /^170([059])\d{7}$/;//å¶ä»è¿è¥å
	var mobileType = '3', hint = '';
	if(isChinaMobile.test(mobile)){// ç§»å¨
		mobileType = '0';
		hint = 'ç§»å¨';
	}else if(isChinaTelcom.test(mobile)){
		mobileType = '1';
		hint = 'çµä¿¡';
	}else if(isChinaUnion.test(mobile)){
		mobileType = '2';
		hint = 'èé';
	}else { //if(isChinaTelcom.test(mobile))
		mobileType = '3';
		hint = 'å¶å®';
	}
	var typeArr = allowType.split(',');
	for(i =0;i<typeArr.length; i++){
		if(typeArr[i] ==mobileType){
			return true;
		}
	}
	$.tooltip('ææªå¼é'+hint+'ç¨æ·æ¯æ!', tripFailTime, false);
			$("#getAuthMessUrl").removeAttr("disabled");
		return false;
}

	/* è·åå¯ç  */
	$("#getpasswd").on("click", function() {
		if ($("#getpasswd").attr("disabled") == 'disabled') {
			return false;
		}
		var userId = $("#userId").val();//è¿ä¸ªæ¯å¸å·,å¨éå¾®ä¿¡åºç¨ä¸­ï¼ä¹æ¯ææºå·

		//æ¯å¾®ä¿¡ä¸­åç­ä¿¡ï¼æ­¤åºç¨åªåç­ä¿¡
		var sendSmsOnly="0";//ä¸º0æ¶
		var  wxcheckmobile = $("#wxcheckmobile").val()
		if(wxcheckmobile != ''){
			var openId = $("#openId").val();
			if(typeof openId != "undefined" && openId != undefined)
			userId = openId;//è¿ä¸ªæ¯å¸å·,å¨å¾®ä¿¡åºè¯¥ä¸­æ¯ä»¥openidä¸ºå¸å·
			sendSmsOnly="1";
		}

		var accountMobile = $("#userId").val();//è¿ä¸ªæ¯ææºå·
		var passwd = $("#passwd");//å¯ç id
		var groupId = $("#groupId").val();
		var pageid = $("#pageid").val();	// è·åæ¨¡çID
		var areaId = $("#areaId").val();
		var wlanacip = $("#wlanacip").val();
		var wlanacname = $("#wlanacname").val();
		var vlanid = $("#vlan").val();
		var ssid = $("#ssid").val();
		var wlanuserip =  $("#wlanuserip").val();
		var operatorastrict  = $("#operatorastrict").val();
		if (accountMobile == "") {
			$.tooltip('è¯·åå¡«åææºå·', tripFailTime, false);
			return false;
		}

//			var checkphone = /^(?:13\d|15\d|17\d|19\d|18[0123456789]|19[0123456789])-?\d{5}(\d{3}|\*{3})$/;
//			if (!checkphone.test(accountMobile)) {
//				$.tooltip('è¯·è¾å¥æ­£ç¡®çææºå·', tripFailTime, false);
//				return false;
//			}
			if (accountMobile.length != 11) {
				$.tooltip('è¯·è¾å¥æ­£ç¡®çææºå·', tripFailTime, false);
				return false;
			}
			if(!checkLimt(accountMobile, operatorastrict)){
				return false;
			}


			// æªåurlè·å¾æéåæ°
			var URLParams = new Array();
			var aParams = document.location.search.substr(1).split('&');
			for (i = 0; i < aParams.length; i++) {
				var aParam = aParams[i].split('=');
				URLParams[aParam[0]] = aParam[1];
			}
			// å¤æ­åæ°ä¸ä¼ å
			if(wlanacname =='' || wlanacname==null){
				 wlanacname = URLParams["wlanacname"];
				if (wlanacname == null) {
					 wlanacname = "";
				}
			}

			if(vlanid =='' || vlanid==null){
				 vlanid = URLParams["vlanid"];
				if (vlanid == null) {
					 vlanid = "";
				}
			}
			if(ssid =='' || ssid==null){
				ssid = URLParams["ssid"];
				if (ssid == null) {
					 ssid = "";
				}
			}

			dealGetPassSMS();
			if(window.console){
				console.log("userId:" + userId +",accountMobile:" + accountMobile +" ,  pageid:"+pageid+ " , wlanacname:" + wlanacname + " , vlanid:" + vlanid + " , ssid:" + ssid+" , wlanuserip:"+wlanuserip );
			}
		//		alert("userId:" + userId +",sendSmsOnly:"+sendSmsOnly+",accountMobile:" + accountMobile +" , pageid:"+pageid+ " , wlanacname:" + wlanacname + " , vlanid:" + vlanid + " , ssid:" + ssid+" , wlanuserip:["+wlanuserip+']');

			$.ajax({
					url : "/sendSms.do",
					type : "POST",
					data : {
						userId : userId,
						accountMobile:accountMobile,
						sendSmsOnly : sendSmsOnly,
						pageId : pageid,
						wlanacname : wlanacname,
						vlanid : vlanid,
						ssid : ssid,
						wlanuserip : wlanuserip
					},
					dataType : "json",
					success : function(json) {
						switch (json.check) {
							case "0":
								$.tooltip('åéæå', tripFailTime, false);
								if(json.passwd != '' && typeof json.passwd !="undefined" && json.passwd != undefined){
									alert("å·²èªå¨å¡«åå¯ç ï¼æ¨çå¯ç æ¯"+json.passwd);
									passwd.val(json.passwd);
								}
								break;
							case "1":
								$.tooltip('åéå¤±è´¥,é¡µé¢ä¸å­å¨', tripFailTime, false);
								break;
							case "2":
								$.tooltip('è¶è¿æå¤§è·åæ¬¡æ°', tripFailTime, false);
								break;
							case "3":
								$.tooltip('ç»ç»ç»æä¸å­å¨', tripFailTime, false);
								break;
							case "4":
								$.tooltip('è¶åºå½å¤©æå¤§ç­ä¿¡åéæ°', tripFailTime, false);
								break;
							case "5":
								$.tooltip('è¶åºå½ææå¤§ç­ä¿¡åéæ°', tripFailTime, false);
								break;
							case "6":
								$.tooltip('ç­ä¿¡åéå¤±è´¥', tripFailTime, false);
								break;
							case "7":
								$.tooltip('å¸å·ä¸å­å¨ï¼ä¸åè®¸å¼æ·', tripFailTime, false);
								break;
							case "8":
								$.tooltip('ææºå·ç ä¸åæ³', tripFailTime, false);
								break;
							case "9":
								$.tooltip('è¯¥å¸å·è¿æ²¡æç»å®ææºå·ç ', tripFailTime, false);
								break;
							case "10":
								$.tooltip('å¥é¤ç»ä¸å­å¨', tripFailTime, false);
								break;
							case "11":
								$.tooltip('è¶è¿åè®¸å¼æ·æ°', tripFailTime, false);
								break;
							case "12":
								$.tooltip('è¯¥ææºå·ç è¾å¥æ ¼å¼ä¸åæ³ï¼è¯·éæ°è¾å¥', tripFailTime, false);
								break;
							case "13":
								$.tooltip('è¯¥ææºå·ç å·²æ³¨åï¼è¯·å¿éè¦æ³¨å', tripFailTime, false);
								break;
							case "14":
								$.tooltip('è¶è¿ææå¼æ·æ°', tripFailTime, false);
								break;
							case "15":
								$.tooltip('è¯¥ææºå·ç å·²ç»å®è´¦å·ï¼è¯·ç´æ¥è¾å¥å¯ç ç»å½', tripFailTime, false);
								break;
							case "16":
								$.tooltip('è¯¥ææºå·ç ä¸åè®¸ç­ä¿¡è®¤è¯ï¼è¯·ç´æ¥è¾å¥å¯ç ç»å½', tripFailTime, false);
								break;
						}
					},
					error : function(json) {
						$.tooltip('åéç­ä¿¡éè¯¯ï¼è¯·ç¨ååè¯!', tripFailTime, false);
					}
			});


	});



	//å¾®ä¿¡åè·³è½¬è®¤è¯
	function wxbindauth(){
			var pageId=$("#pageid").val();
			var initIp=$("#wlanuserip").val();
			var wlanuserip=ip2int(initIp);//å¨URLé¾æ¥ä¸­ç´æ¥ä¼ éIPæä¸å®é£é©ï¼å¯ä»¥ä¿®æ¹IPæ ¼å¼
		    //alert(wlanuserip);
			//alert(_int2iP(wlanuserip));
			var wlanacname=$("#wlanacname").val();
			var wlanacip=$("#wlanacip").val();
			var ssid=$("#ssid").val();
			var vlan=$("#vlan").val();
			var url="/wechatOauthCheckMobile.do"+"?pageId="+pageId+"&wlanuserip="+wlanuserip+"&wlanacname="+wlanacname+"&wlanacip="+wlanacip+"&ssid="+ssid+"&vlan="+vlan;

			window.location.href=url;
	}
	// æ®éfromæäº¤
	function comFromSubmit(){
		$("#command").submit();
	}

	//å¨å¾®ä¿¡åç»å®ææºå·ç 
	$("#mobileCheckBind").on("click",function(){
		var  userId = $("#userId").val(),
				passwd = $("#passwd").val(),
				openId = $("#openId").val();
		var ismustgz = $("#ismustgz").val();
		if(userId==""||passwd==""){
			$.tooltip('ææºå·åéªè¯ç ä¸è½ä¸ºç©º', tripFailTime, false);
			return false;
		}
		$.ajax({
			url : '/checkUserMobile.do',
				data : {
					openId : openId,
					mobile : userId,
					passwd : passwd
					},
				type : 'POST',
				dataType : 'json',
				success :function(rst){
					switch(rst.check){
						case 0:
							$.tooltip('ç»å®æå,æ­£å¨è®¤è¯ï¼è¯·ç¨ç­...', tripFailTime, false);
							if(ismustgz!= '2'){
								 wxbindauth();
							}else{
								comFromSubmit()
							}

							break;
						case 1:
								$.tooltip('æ ¡éªçå¸å·æææºå·ç ä¸è½ä¸ºç©º', tripFailTime, false);
							break;
						case 2:
								$.tooltip('ç»å®çç¨æ·å¸å·ä¸å­å¨', tripFailTime, false);
							break;
						case 3:
								$.tooltip('ææºå·ç å·²è¢«ç»å®', tripFailTime, false);
							break;
						case 4:
								$.tooltip('è¾å¥çç­ä¿¡éªè¯ç ä¸å¹é', tripFailTime, false);
							break;
						case 5:
								$.tooltip('å¤çå¼å¸¸,è¯·èç³»ç®¡çå', tripFailTime, false);
							break;
					}
				},error : function(rst){
					$.tooltip('å¼å¸¸å¦,è¯·èç³»ç®¡çå!', tripFailTime, false);
				//	alert('æäº¤é®å·å¤±è´¥');
				}
		});
	});


	/* è®°ä½å¯ç  */
	var isRemind = $("#isRemind").val(), remInfo = $("#remInfo");
	function initRmind(){
		if(remInfo.is(".divCheckBoxNoSel")){
			 remInfo.toggleClass("divCheckBoxSel");
			 remInfo.toggleClass("divCheckBoxNoSel");
		}
	}
	/* å¾®ä¿¡æµè§å¨ */
	function is_Wx(){
		var ua = navigator.userAgent.toLowerCase();
		if(ua.match(/MicroMessenger/i)=="micromessenger") {
			return true;
		} else {
			return false;
		}
	}


/* è®¤è¯å¤ç */
$(function() {
	var once = 1;
	if(isRemind == '1'){ // è®°ä½å¯ç 
		initRmind();
	}
	window.isTermsCheck = 1;
	if ($("#termsDesc").length == 0 && $("#termsDesc1").length > 0) {
		if(window.console){
			console.log("éè¯»æ¡æ¬¾æ¹æ¡1");
		}
		isTermsCheck = 2;
	} else if ($("#termsDesc").length == 0 && $("#termsDesc1").length == 0) {
		if(window.console){
			console.log("éè¯»æ¡æ¬¾æ¹æ¡2");
		}
		isTermsCheck = 2;
	} else if ($("#termsDesc").length > 0 && $("#termsDesc1").length == 0) {
		if(window.console){
			console.log("éè¯»æ¡æ¬¾æ¹æ¡3");
		}
		isTermsCheck = 1;
	}
	if(window.console){
		console.log("éè¯»æ¡æ¬¾ï¼" + isTermsCheck);
	}
	$("#termsDesc").bind("click", function() {
		isTermsCheck = isTermsCheck + 1;
	});

	$("#termsDesc1").bind("click", function() {
		isTermsCheck = isTermsCheck + 1;
	});

	$("#openWxFixed").bind("click", function() {
		$("#notice_pic_first").remove();
		$("#end_allscreen").remove();
		$("#openWxFixed").hide();
	});

	/* æäº¤è¡¨åå¤ç */
	function subCheckParam() {
		// æ®éç»å½ï¼éè¦éªè¯ç»å½ä¿¡æ¯
		var  termsDesc = $("#termsDesc"), termsDesc1 = $("#termsDesc1"), termsDesc2 = $("#termsDesc2"), remInfo = $("#remInfo"), isRemind = $("#isRemind");
		if ($("#loginType").val() == '') {
			if ($("#userId").val() == "") {
				$.tooltip('æªå¡«åç¨æ·å¸å·', tripFailTime, false);
				$("#userId").focus();
				return false;
			}
			if ($("#passwd").val() == "") {
				$.tooltip('æªå¡«åå¯ç ', tripFailTime, false);
				$("#passwd").focus();
				return false;
			}
			if(termsDesc.is(".divCheckBoxNoSel") || termsDesc1.is(".divCheckBoxNoSel") || termsDesc2.is(".divCheckBoxNoSel")){
				$.tooltip('æªç¡®è®¤éè¯»ä¸ç½æå¡æ¡æ¬¾', tripFailTime, false);
				return false;
			}
			if(remInfo.is(".divCheckBoxSel")){
				isRemind.val('1');
			}else{
				isRemind.val('0');
			}
		}

		// å¦ææ¯WISPr WIFIåè®®ï¼åä¸è¿è¡æ®éè®¤è¯å¤ç
		if ($("#portalVer").val() == '3') {
			$("#loginType").val("wispr");
		}

		if (isHasQuan_center) {
			$("#notice_pic_center").show();
			if ($("#notice_center").children().length > 0) {
				var notice_center_width = clientWidth;
				var notice_center_height = clientHeight;
				if(window.console){
				console.log("è®¤è¯ä¸­å¾çï¼widthï¼" + notice_center_width + ",height:" + notice_center_height);
					}
				if ($("#notice_center").children().length <= 0) {
					$('#notice_pic_center').width(notice_center_width);
					$('#notice_pic_center').height(notice_center_height);
				}
			}

			new timingAllScreen(timeQuan_center, 4);
		} else {

			$.tooltip('æ­£å¨è®¤è¯ä¸­,è¯·ç¨å!', tripFailTime, false);
			$("#submitForm").attr("disabled",true);
			$("#submitForm").css("pointer-events","none");
			var urlPam = $("#urlParameter").val();
			$("#goLoginForm").attr("action", "/webauth.do?" + urlPam).submit();
		}
	}
	/* å¿«éè®¤è¯ */
	$("#quickAuth").bind("click", function() {
		if ($("#userId").length == 0) {
			$("#goLoginForm").append('<input id="userId" type="hidden" name="userId" value="' + $("#userid1").val() + '"/>');
		} else {
			$("#userId").val($("#userid1").val());
		}
		if ($("#passwd").length == 0) {
			$("#goLoginForm").append('<input id="passwd" type="hidden" name="passwd" value="' + $("#passwd1").val() + '"/>');
		} else {
			$("#passwd").val($("#passwd1").val());
		}

		/* å¼éåè´¹ä¸ç½ */
		if ($("#listbindmac").val() != '2' && $("#auth_type").val() == '1') {
			$("#userId").val($("#userid1").val());
			$("#passwd").val($("#passwd1").val());
		}

		limitSubmit();
	});

	/* éå¶ç¹å»æ¬¡æ° */
	function limitSubmit(){
		if(once == 1){
			once ++;
			subCheckParam();
		}else{
				$.tooltip('æ¢ç¹å¿,ä½ ç¹å¾å¤ªå¿«å¦!', tripFailTime, false);
				once ++;
		}
		    setTimeout( function() {
				once = 1;

			}, 7000 );
	}

	// ç¹å»ç»å½å¤ç
	$("#submitForm").on("click", function() {
		limitSubmit();

	});

	// ç¹å»å¾®ä¿¡ç»å½å¤ç
	/*
	$("#wxSwitch").on("click", function() {
		alert("wxSwitch click");
		if ($("#terminalType").val() != '2') {
			$("#wxContainer").show();
			$("#userContainer").hide();
		}
		$("#loginType").val("weixin");
	});

	// ç¹å»åå¼
	$("#recharge").on("click",function(){


		window.location.href = "/self/cardCharge.do";
	});
	*/
	// ç¹å»å¾®èç»å½å¤ç
	$("#wbSwitch").on("click", function() {
		window.location.href = $("#wbUrl").val();
	});

	/* qqç»å½ */
	$("#qqSwitch").on("click", function() {
		window.location.href = $("#wbUrl").val();
	});

	// ç¹å»ç¨æ·ç»å½çå¤ç
	$("#userLogin").on("click", function() {
		$("#wxContainer").hide();
		$("#userContainer").show();
		$("#loginType").val("");
	});

	// è·³è½¬ç¨æ·èªå©é¡µé¢
	$("#goUserSelfHelp").on("click", function() {
		window.location.href = "/login.do";
	});

	$(document).keyup(function(e) {
		var curKey = e.which;
		if (curKey == 13) {
			limitSubmit();
		}
	});
});

//ç¨æ·åè¾å¥æ¡å¤±å»ç¦ç¹èªå¨è½¬æ¢ä¸ºå°å
$(document).ready(function() {
    $('#userId').on('blur', function() {
        $(this).val($(this).val().toLowerCase());
    });

    $('#goLoginForm').on('submit', function(event) {
        // 1. è·åè¾å¥æ¡å¯¹è±¡
        var $input = $(this).find('#userId');
        
        // 2. è·åå½åå¼ï¼è½¬æ¢ä¸ºå°åï¼å¹¶éæ°èµå¼
        var lowerCaseValue = $input.val().toLowerCase();
        $input.val(lowerCaseValue);
    });
});


