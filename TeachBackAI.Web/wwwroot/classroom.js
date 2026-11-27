for (const canvas of document.querySelectorAll('canvas[data-points]')) {
  new Chart(canvas, {type:'line',data:{labels:canvas.dataset.labels.split(','),datasets:[{
    label:'Estimated understanding',data:canvas.dataset.points.split(',').map(Number),
    borderColor:'#2857bd',backgroundColor:'#e0eafd',fill:true,tension:0.2
  }]}, options:{maintainAspectRatio:false,scales:{y:{min:0,max:100}}}});
}
document.addEventListener('submit', event => {
  const button=event.submitter;
  if(button){button.disabled=true;button.setAttribute('aria-busy','true');button.textContent='Working…';}
});
window.addEventListener('pageshow', event => {if(event.persisted) location.reload();});
